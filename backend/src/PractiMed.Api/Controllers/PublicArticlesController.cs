using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Plans;

namespace PractiMed.Api.Controllers;

/// <summary>
/// The public reading surface for articles. Only Published articles of an approved, active facility
/// are listed or served; a facility whose plan lapsed keeps every article published and readable,
/// which is exactly the difference between "cannot publish" and "loses content".
/// </summary>
[ApiController]
[Route("api/articles")]
[EnableRateLimiting("public-api")]
public class PublicArticlesController : ControllerBase
{
    private readonly PractiMedDbContext _db;

    public PublicArticlesController(PractiMedDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<PublicArticleSummaryDto>>> List(
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = pageSize is < 1 or > 50 ? 10 : pageSize;
        var now = DateTime.UtcNow;

        var query = _db.Articles.AsNoTracking()
            // A lapsed plan hides its articles from visitors; the rows stay untouched, so renewing
            // brings them back exactly as they were. Only the public read is gated, never the data.
            .Where(a => a.Status == ArticleStatus.Published
                && a.Facility.IsActive
                && a.Facility.ApprovalStatus == "Approved"
                && a.Facility.Plan == PlanPolicy.Gold && (a.Facility.PlanExpiresAt == null || a.Facility.PlanExpiresAt > now));

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(a =>
                EF.Functions.Like(a.TitleAr, $"%{term}%")
                || EF.Functions.Like(a.SummaryAr, $"%{term}%"));
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page > totalPages)
        {
            page = totalPages;
        }

        var rows = await query
            .OrderByDescending(a => a.PublishedAt ?? a.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new PublicArticleSummaryDto(
                a.Id,
                a.TitleAr,
                a.Slug,
                a.SummaryAr,
                a.PublishedAt,
                a.Facility.NameAr,
                a.FacilityId,
                a.Facility.Governorate.NameAr,
                a.Facility.Plan == PlanPolicy.Gold && (a.Facility.PlanExpiresAt == null || a.Facility.PlanExpiresAt > now)))
            .ToListAsync(ct);

        return Ok(new PagedResultDto<PublicArticleSummaryDto>(rows, totalCount, page, pageSize, totalPages));
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<PublicArticleDetailDto>> Get(string slug, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var article = await _db.Articles.AsNoTracking()
            .Where(a => a.Slug == slug
                && a.Status == ArticleStatus.Published
                && a.Facility.IsActive
                && a.Facility.ApprovalStatus == "Approved"
                && a.Facility.Plan == PlanPolicy.Gold && (a.Facility.PlanExpiresAt == null || a.Facility.PlanExpiresAt > now))
            .Select(a => new PublicArticleDetailDto(
                a.Id,
                a.TitleAr,
                a.Slug,
                a.SummaryAr,
                a.BodyAr,
                a.PublishedAt,
                a.Facility.NameAr,
                a.FacilityId,
                a.Facility.FacilityType.NameAr,
                a.Facility.Governorate.NameAr,
                a.Facility.CityArea,
                a.Facility.Plan == PlanPolicy.Gold && (a.Facility.PlanExpiresAt == null || a.Facility.PlanExpiresAt > now),
                a.Facility.Contact != null ? a.Facility.Contact.PhoneNumber : null,
                a.Facility.Contact != null ? a.Facility.Contact.WhatsAppNumber : null))
            .FirstOrDefaultAsync(ct);

        return article is null
            ? NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "هذا المقال غير موجود أو لم يُنشر بعد."))
            : Ok(article);
    }
}
