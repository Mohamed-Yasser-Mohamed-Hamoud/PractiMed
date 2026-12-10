using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Filters;
using PractiMed.Api.Payments;
using PractiMed.Api.Plans;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

/// <summary>Dashboard numbers, article moderation, the student directory and the audit log.</summary>
[ApiController]
[Route("api/admin")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "AdminOnly")]
public class AdminContentController : ControllerBase
{
    private readonly PractiMedDbContext _db;

    public AdminContentController(PractiMedDbContext db) => _db = db;

    [HttpGet("dashboard")]
    [RequireAdminPermission(AdminPermissions.StatisticsView)]
    public async Task<ActionResult<AdminDashboardDto>> Dashboard(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var soon = now.AddDays(14);

        // The dashboard feed is a short list of who changed what. Plan and payment lines repeat for
        // every subscription, so they stay in the subscriptions log and out of this box.
        var recent = await _db.AdminAuditLogs.AsNoTracking()
            .Where(a => a.Action != AdminAudit.PlanChanged
                && a.Action != AdminAudit.PaymentApproved
                && a.Action != AdminAudit.PaymentRejected
                && a.Action != AdminAudit.PaymentSettingsChanged)
            .OrderByDescending(a => a.Id)
            .Take(8)
            .Select(a => new AdminRecentActivityDto(a.Id, a.ActorEmail, a.Action, a.TargetType, a.TargetId, a.Details, a.CreatedAt))
            .ToListAsync(ct);

        return Ok(new AdminDashboardDto(
            TotalFacilities: await _db.Facilities.CountAsync(ct),
            ApprovedFacilities: await _db.Facilities.CountAsync(f => f.ApprovalStatus == "Approved", ct),
            PendingApprovals: await _db.Facilities.CountAsync(f => f.ApprovalStatus == "Pending", ct),
            SuspendedFacilities: await _db.Facilities.CountAsync(f => !f.IsActive, ct),
            GoldFacilities: await _db.Facilities.CountAsync(f => f.Plan == PlanPolicy.Gold && (f.PlanExpiresAt == null || f.PlanExpiresAt > now), ct),
            ExpiringSoon: await _db.Facilities.CountAsync(f => f.Plan == PlanPolicy.Gold && f.PlanExpiresAt != null && f.PlanExpiresAt > now && f.PlanExpiresAt <= soon, ct),
            TotalProviders: await _db.Users.CountAsync(u => u.Role.Name == AdminRoles.Provider, ct),
            TotalStudents: await _db.Users.CountAsync(u => u.Role.Name == AdminRoles.Student, ct),
            TotalEquipment: await _db.Equipment.CountAsync(ct),
            TotalTraining: await _db.TrainingOpportunities.CountAsync(ct),
            TotalArticles: await _db.Articles.CountAsync(ct),
            PendingArticles: await _db.Articles.CountAsync(a => a.Status == ArticleStatus.PendingReview, ct),
            AdminCount: await _db.Users.CountAsync(u => u.Role.Name == AdminRoles.Admin || u.Role.Name == AdminRoles.SuperAdmin, ct),
            RecentActivity: recent));
    }

    /// <summary>One small call for the sidebar badges, so a waiting request is visible from any page.</summary>
    [HttpGet("notifications")]
    public async Task<ActionResult<AdminNotificationsDto>> Notifications(CancellationToken ct)
    {
        return Ok(new AdminNotificationsDto(
            PendingPayments: await _db.PaymentRequests.CountAsync(p => p.Status == PaymentStatus.Pending, ct),
            PendingApprovals: await _db.Facilities.CountAsync(f => f.ApprovalStatus == "Pending", ct),
            PendingArticles: await _db.Articles.CountAsync(a => a.Status == ArticleStatus.PendingReview, ct)));
    }

    [HttpGet("articles")]
    public async Task<ActionResult<PagedResultDto<AdminArticleRowDto>>> Articles(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = pageSize is < 1 or > 50 ? 20 : pageSize;

        var query = _db.Articles.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
        {
            var wanted = status.Trim();
            if (ArticleStatus.IsKnown(wanted))
            {
                query = query.Where(a => a.Status == wanted);
            }
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page > totalPages)
        {
            page = totalPages;
        }

        var rows = await query
            .OrderBy(a => a.Status == ArticleStatus.PendingReview ? 0 : 1)
            .ThenByDescending(a => a.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AdminArticleRowDto(
                a.Id, a.FacilityId, a.Facility.NameAr, a.TitleAr, a.Slug, a.Status, a.SummaryAr,
                a.CreatedAt, a.UpdatedAt, a.PublishedAt, a.RejectionReason))
            .ToListAsync(ct);

        return Ok(new PagedResultDto<AdminArticleRowDto>(rows, totalCount, page, pageSize, totalPages));
    }

    [HttpPost("articles/{id:int}/review")]
    [RequireAntiforgery]
    [RequireAdminPermission(AdminPermissions.ArticlesReview)]
    public async Task<ActionResult<AdminArticleRowDto>> Review(int id, ArticleReviewRequest request, CancellationToken ct)
    {
        var decision = (request.Decision ?? string.Empty).Trim().ToLowerInvariant();
        if (decision is not ("publish" or "reject"))
        {
            ModelState.AddModelError(nameof(request.Decision), "القرار يجب أن يكون Publish أو Reject.");
            return ValidationProblem(ModelState);
        }

        var article = await _db.Articles.Include(a => a.Facility).FirstOrDefaultAsync(a => a.Id == id, ct);
        if (article is null)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "المقال غير موجود."));
        }

        var now = DateTime.UtcNow;
        article.ReviewedByUserId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId) ? adminId : null;
        article.UpdatedAt = now;

        if (decision == "publish")
        {
            article.Status = ArticleStatus.Published;
            article.PublishedAt = now;
            article.RejectionReason = null;
            AdminAudit.Record(_db, HttpContext, AdminAudit.ArticlePublished, "article", article.Id, article.TitleAr);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                ModelState.AddModelError(nameof(request.Reason), "سبب الرفض مطلوب.");
                return ValidationProblem(ModelState);
            }

            article.Status = ArticleStatus.Rejected;
            article.RejectionReason = request.Reason.Trim();
            AdminAudit.Record(_db, HttpContext, AdminAudit.ArticleRejected, "article", article.Id,
                $"{article.TitleAr} — {request.Reason.Trim()}");
        }

        await _db.SaveChangesAsync(ct);

        return Ok(new AdminArticleRowDto(
            article.Id, article.FacilityId, article.Facility.NameAr, article.TitleAr, article.Slug,
            article.Status, article.SummaryAr, article.CreatedAt, article.UpdatedAt, article.PublishedAt, article.RejectionReason));
    }

    [HttpGet("students")]
    public async Task<ActionResult<PagedResultDto<AdminStudentRowDto>>> Students(
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = pageSize is < 1 or > 50 ? 20 : pageSize;

        var query = _db.Users.AsNoTracking().Where(u => u.Role.Name == AdminRoles.Student);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(u => EF.Functions.Like(u.FullName, $"%{term}%") || EF.Functions.Like(u.Email, $"%{term}%"));
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page > totalPages)
        {
            page = totalPages;
        }

        var rows = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new AdminStudentRowDto(u.Id, u.FullName, u.Email, u.PhoneNumber, u.IsActive, u.CreatedAt))
            .ToListAsync(ct);

        return Ok(new PagedResultDto<AdminStudentRowDto>(rows, totalCount, page, pageSize, totalPages));
    }

    [HttpGet("audit")]
    public async Task<ActionResult<PagedResultDto<AdminAuditEntryDto>>> Audit(
        [FromQuery] string? action,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = pageSize is < 1 or > 100 ? 30 : pageSize;

        var query = _db.AdminAuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(action) && !string.Equals(action, "All", StringComparison.OrdinalIgnoreCase))
        {
            var wanted = action.Trim();
            query = query.Where(a => a.Action == wanted);
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page > totalPages)
        {
            page = totalPages;
        }

        var rows = await query
            .OrderByDescending(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AdminAuditEntryDto(a.Id, a.ActorEmail, a.ActorRole, a.Action, a.TargetType, a.TargetId, a.Details, a.IpAddress, a.CreatedAt))
            .ToListAsync(ct);

        return Ok(new PagedResultDto<AdminAuditEntryDto>(rows, totalCount, page, pageSize, totalPages));
    }
}
