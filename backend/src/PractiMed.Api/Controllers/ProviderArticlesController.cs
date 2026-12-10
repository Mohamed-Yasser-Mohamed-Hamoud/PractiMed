using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Filters;
using PractiMed.Api.Plans;

namespace PractiMed.Api.Controllers;

/// <summary>
/// Articles under the provider's own facility name. Creating and editing need an active Gold plan;
/// a lapsed plan keeps every row and every published article readable, it only stops new work.
/// A provider's article goes public as soon as it is written, and an edit republishes it, so there
/// is no review queue in front of it. Each query is scoped by OwnerUserId, so another provider's
/// article answers 404.
/// </summary>
[ApiController]
[Route("api/provider/articles")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "ProviderOnly")]
public class ProviderArticlesController : ProviderControllerBase
{
    private readonly PractiMedDbContext _db;

    public ProviderArticlesController(PractiMedDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProviderArticleDto>>> List(CancellationToken ct)
    {
        var rows = await _db.Articles.AsNoTracking()
            .Where(a => a.Facility.OwnerUserId == CurrentUserId)
            .OrderByDescending(a => a.UpdatedAt)
            .Select(a => new ProviderArticleDto(
                a.Id, a.TitleAr, a.Slug, a.SummaryAr, a.BodyAr, a.Status, a.RejectionReason,
                a.CreatedAt, a.UpdatedAt, a.SubmittedAt, a.PublishedAt))
            .ToListAsync(ct);

        return Ok(rows);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProviderArticleDto>> Get(int id, CancellationToken ct)
    {
        var article = await _db.Articles.AsNoTracking()
            .Where(a => a.Id == id && a.Facility.OwnerUserId == CurrentUserId)
            .Select(a => new ProviderArticleDto(
                a.Id, a.TitleAr, a.Slug, a.SummaryAr, a.BodyAr, a.Status, a.RejectionReason,
                a.CreatedAt, a.UpdatedAt, a.SubmittedAt, a.PublishedAt))
            .FirstOrDefaultAsync(ct);

        return article is null ? NotFoundArabic("هذا المقال غير موجود أو لا يخص منشأتك.") : Ok(article);
    }

    [HttpPost]
    [RequireAntiforgery]
    public async Task<ActionResult<ProviderArticleDto>> Create(ProviderArticleUpsertRequest request, CancellationToken ct)
    {
        var facility = await OwnFacilityAsync(ct);
        if (facility is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        if (!facility.IsGold)
        {
            return GoldRequired();
        }

        var now = DateTime.UtcNow;
        var article = new Article
        {
            FacilityId = facility.Id,
            TitleAr = request.TitleAr.Trim(),
            SummaryAr = request.SummaryAr.Trim(),
            BodyAr = request.BodyAr.Trim(),
            Status = ArticleStatus.Published,
            SubmittedAt = now,
            PublishedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };
        article.Slug = await BuildUniqueSlugAsync(article.TitleAr, null, ct);

        _db.Articles.Add(article);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { id = article.Id }, ToDto(article));
    }

    [HttpPut("{id:int}")]
    [RequireAntiforgery]
    public async Task<ActionResult<ProviderArticleDto>> Update(int id, ProviderArticleUpsertRequest request, CancellationToken ct)
    {
        var facility = await OwnFacilityAsync(ct);
        if (facility is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        if (!facility.IsGold)
        {
            return GoldRequired();
        }

        var article = await _db.Articles.FirstOrDefaultAsync(a => a.Id == id && a.FacilityId == facility.Id, ct);
        if (article is null)
        {
            return NotFoundArabic("هذا المقال غير موجود أو لا يخص منشأتك.");
        }

        // Editing republishes: the provider's new text is public as soon as it is saved, and any
        // earlier rejection note stops applying.
        var now = DateTime.UtcNow;
        article.TitleAr = request.TitleAr.Trim();
        article.SummaryAr = request.SummaryAr.Trim();
        article.BodyAr = request.BodyAr.Trim();
        article.UpdatedAt = now;
        article.Status = ArticleStatus.Published;
        article.SubmittedAt ??= now;
        article.PublishedAt ??= now;
        article.RejectionReason = null;

        article.Slug = await BuildUniqueSlugAsync(article.TitleAr, article.Id, ct);
        await _db.SaveChangesAsync(ct);

        return Ok(ToDto(article));
    }

    [HttpPost("{id:int}/submit")]
    [RequireAntiforgery]
    public async Task<ActionResult<ProviderArticleDto>> Submit(int id, CancellationToken ct)
    {
        var facility = await OwnFacilityAsync(ct);
        if (facility is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        if (!facility.IsGold)
        {
            return GoldRequired();
        }

        var article = await _db.Articles.FirstOrDefaultAsync(a => a.Id == id && a.FacilityId == facility.Id, ct);
        if (article is null)
        {
            return NotFoundArabic("هذا المقال غير موجود أو لا يخص منشأتك.");
        }

        if (article.Status is not (ArticleStatus.Draft or ArticleStatus.Rejected))
        {
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict, "Conflict", "لا يمكن إرسال هذا المقال للمراجعة في حالته الحالية."));
        }

        article.Status = ArticleStatus.PendingReview;
        article.SubmittedAt = DateTime.UtcNow;
        article.UpdatedAt = DateTime.UtcNow;
        article.RejectionReason = null;
        await _db.SaveChangesAsync(ct);

        return Ok(ToDto(article));
    }

    [HttpDelete("{id:int}")]
    [RequireAntiforgery]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var facility = await OwnFacilityAsync(ct);
        if (facility is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        // Read-only means read-only: a lapsed plan keeps its published articles as they are.
        if (!facility.IsGold)
        {
            return GoldRequired();
        }

        var article = await _db.Articles
            .FirstOrDefaultAsync(a => a.Id == id && a.Facility.OwnerUserId == CurrentUserId, ct);
        if (article is null)
        {
            return NotFoundArabic("هذا المقال غير موجود أو لا يخص منشأتك.");
        }

        // A provider owns their articles, so a published one can be removed too. The owner is
        // scoped above, so this only ever reaches the facility's own rows.
        _db.Articles.Remove(article);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private ObjectResult GoldRequired() => new(new ApiErrorResponse(
        StatusCodes.Status403Forbidden, "Forbidden",
        "المقالات متاحة في باقة Gold فقط. يمكنك الترقية من صفحة «الباقة»."))
    { StatusCode = StatusCodes.Status403Forbidden };

    private sealed record OwnFacilityInfo(int Id, bool IsGold);

    private async Task<OwnFacilityInfo?> OwnFacilityAsync(CancellationToken ct)
    {
        var facility = await _db.Facilities.AsNoTracking()
            .Where(f => f.OwnerUserId == CurrentUserId)
            .Select(f => new { f.Id, f.Plan, f.PlanExpiresAt })
            .FirstOrDefaultAsync(ct);

        return facility is null
            ? null
            : new OwnFacilityInfo(facility.Id, PlanPolicy.IsGoldActive(facility.Plan, facility.PlanExpiresAt));
    }

    private static ProviderArticleDto ToDto(Article a) => new(
        a.Id, a.TitleAr, a.Slug, a.SummaryAr, a.BodyAr, a.Status, a.RejectionReason,
        a.CreatedAt, a.UpdatedAt, a.SubmittedAt, a.PublishedAt);

    /// <summary>Server-generated slug: the title, folded to a URL-safe form, with a numeric suffix if taken.</summary>
    private async Task<string> BuildUniqueSlugAsync(string title, int? excludeId, CancellationToken ct)
    {
        var baseSlug = Slugify(title);
        var candidate = baseSlug;
        var counter = 2;

        while (await _db.Articles.AnyAsync(a => a.Slug == candidate && (excludeId == null || a.Id != excludeId), ct))
        {
            candidate = $"{baseSlug}-{counter}";
            counter++;
            if (counter > 200)
            {
                candidate = $"{baseSlug}-{Guid.NewGuid():N}"[..40];
                break;
            }
        }

        return candidate;
    }

    internal static string Slugify(string title)
    {
        var builder = new StringBuilder(title.Length);
        var lastWasDash = false;

        foreach (var ch in title.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(ch);
                lastWasDash = false;
            }
            else if (char.IsWhiteSpace(ch) || ch is '-' or '_' || char.GetUnicodeCategory(ch) == UnicodeCategory.OtherPunctuation)
            {
                if (!lastWasDash && builder.Length > 0)
                {
                    builder.Append('-');
                    lastWasDash = true;
                }
            }
        }

        var slug = builder.ToString().Trim('-');
        if (slug.Length == 0)
        {
            slug = "article";
        }

        return slug.Length > 120 ? slug[..120].Trim('-') : slug;
    }
}
