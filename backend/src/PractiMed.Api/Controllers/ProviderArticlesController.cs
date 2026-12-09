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
/// Articles under the provider's own facility name. Creating, editing and submitting need an active
/// Gold plan; a lapsed plan keeps every row and every published article readable, it only stops new
/// work. Each query is scoped by OwnerUserId, so another provider's article answers 404.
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
            Status = ArticleStatus.Draft,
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

        // A pending article is locked while the reviewer reads it. A published one is not: an
        // active Gold provider may revise it, and the edit returns it to draft so the new text
        // goes back through review before it is public again.
        if (article.Status == ArticleStatus.PendingReview)
        {
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict, "Conflict",
                "المقال قيد المراجعة، لا يمكن تعديله حتى تُحسم المراجعة."));
        }

        article.TitleAr = request.TitleAr.Trim();
        article.SummaryAr = request.SummaryAr.Trim();
        article.BodyAr = request.BodyAr.Trim();
        article.UpdatedAt = DateTime.UtcNow;
        if (article.Status is ArticleStatus.Rejected or ArticleStatus.Published)
        {
            // A rejected or published article goes back to draft so the provider can resubmit it
            // and the reviewer sees the new text before it is public again.
            article.Status = ArticleStatus.Draft;
            article.RejectionReason = null;
        }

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
        var article = await _db.Articles
            .FirstOrDefaultAsync(a => a.Id == id && a.Facility.OwnerUserId == CurrentUserId, ct);
        if (article is null)
        {
            return NotFoundArabic("هذا المقال غير موجود أو لا يخص منشأتك.");
        }

        if (article.Status == ArticleStatus.Published)
        {
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict, "Conflict",
                "المقالات المنشورة تبقى محفوظة. اطلب من الإدارة إيقافها بدلاً من حذفها."));
        }

        _db.Articles.Remove(article);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private ObjectResult GoldRequired() => new(new ApiErrorResponse(
        StatusCodes.Status403Forbidden, "Forbidden",
        "المقالات متاحة في باقة Gold فقط. تواصل مع إدارة المنصة للترقية."))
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
