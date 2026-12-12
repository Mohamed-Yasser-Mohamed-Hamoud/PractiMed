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

    /// <summary>
    /// Deactivates or reactivates one student account. A deactivated account cannot sign in, and the
    /// cookies it already holds stop working on their next request because the security stamp is
    /// rotated; its data is left exactly as it is. Admin accounts are refused here: they are managed
    /// from the admin team page, where permissions and the last-admin rule live.
    /// </summary>
    [HttpPost("students/{id:int}/status")]
    [RequireAntiforgery]
    public async Task<ActionResult<AdminStudentRowDto>> SetStudentStatus(
        int id, AdminAccountStatusRequest request, CancellationToken ct)
    {
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null || user.Role.Name != AdminRoles.Student)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "حساب الطالب غير موجود."));
        }

        if (await _db.AdminPermissions.AnyAsync(a => a.UserId == id, ct))
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest, "Bad Request", "هذا حساب إدارة، ولا يُدار من صفحة الطلاب."));
        }

        if (user.IsActive != request.IsActive)
        {
            user.IsActive = request.IsActive;
            if (!request.IsActive)
            {
                // Kills every open student cookie for that account on its next request.
                user.SecurityStamp = Guid.NewGuid().ToString("N");
            }

            AdminAudit.Record(_db, HttpContext,
                request.IsActive ? AdminAudit.StudentReactivated : AdminAudit.StudentDeactivated,
                "student", user.Id,
                $"{(request.IsActive ? "Reactivated" : "Deactivated")} {user.Email}");

            await _db.SaveChangesAsync(ct);
        }

        return Ok(new AdminStudentRowDto(user.Id, user.FullName, user.Email, user.PhoneNumber, user.IsActive, user.CreatedAt));
    }

    /// <summary>
    /// Deletes a student account and every row that points at it, so the delete can never fail on a
    /// constraint: comments he wrote, comments left on his profile, reports about his profile, his
    /// student profile, his role grants, his confirmation, code and throttle rows. Money records and
    /// grants he handed to someone else survive, unlinked. A student who owns a facility is refused
    /// here, because that facility has its own content and its own delete path.
    /// </summary>
    [HttpPost("students/{id:int}/deletion")]
    [RequireAntiforgery]
    public async Task<ActionResult> DeleteStudent(int id, CancellationToken ct)
    {
        var user = await _db.Users.AsNoTracking().Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null || user.Role.Name != AdminRoles.Student)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "حساب الطالب غير موجود."));
        }

        if (await _db.AdminPermissions.AnyAsync(a => a.UserId == id, ct))
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest, "Bad Request", "هذا حساب إدارة، ولا يُدار من صفحة الطلاب."));
        }

        if (await _db.Facilities.AnyAsync(f => f.OwnerUserId == id, ct))
        {
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict, "Conflict",
                "هذا الحساب يملك منشأة. احذف المنشأة من صفحة المنشآت أولاً، ثم احذف الحساب."));
        }

        await using var transaction = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(ct)
            : null;

        // Written before the rows go, while the account still exists to name.
        AdminAudit.Record(_db, HttpContext, AdminAudit.StudentAccountDeleted, "student", id,
            $"Deleted student account {user.Email}");
        await _db.SaveChangesAsync(ct);

        await _db.Reviews.Where(r => r.AuthorUserId == id).ExecuteDeleteAsync(ct);
        await _db.Reviews
            .Where(r => r.TargetType == PractiMed.Api.Entities.Review.TargetStudent && r.StudentUserId == id)
            .ExecuteDeleteAsync(ct);

        // A report carries no foreign key, so it is cleared by the target it names.
        await _db.Reports
            .Where(r => r.TargetType == PractiMed.Api.Entities.Review.TargetStudent && r.TargetId == id)
            .ExecuteDeleteAsync(ct);

        await _db.StudentProfiles.Where(p => p.UserId == id).ExecuteDeleteAsync(ct);

        // Grants he holds go with him; a grant he gave to someone else stays, unlinked.
        await _db.UserRoleGrants.Where(g => g.UserId == id).ExecuteDeleteAsync(ct);
        await _db.UserRoleGrants
            .Where(g => g.GrantedByUserId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(g => g.GrantedByUserId, (int?)null), ct);

        await _db.PaymentRequests
            .Where(p => p.SubmittedByUserId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.SubmittedByUserId, (int?)null), ct);
        await _db.PaymentRequests
            .Where(p => p.ReviewedByUserId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.ReviewedByUserId, (int?)null), ct);

        // The confirmation row's foreign key is restrictive in the database even though the model
        // calls it a cascade, so the account's own rows go first, in the same order the provider
        // delete uses: codes, throttles, confirmations, then the account.
        await _db.EmailCodeRequests.Where(c => c.UserId == id).ExecuteDeleteAsync(ct);
        await _db.LoginThrottles.Where(t => t.UserId == id).ExecuteDeleteAsync(ct);
        await _db.AccountConfirmations.Where(c => c.UserId == id).ExecuteDeleteAsync(ct);
        await _db.AccountConfirmations
            .Where(c => c.ConfirmedByUserId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ConfirmedByUserId, (int?)null), ct);

        await _db.Users.Where(u => u.Id == id).ExecuteDeleteAsync(ct);

        if (transaction is not null)
        {
            await transaction.CommitAsync(ct);
        }

        return NoContent();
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
