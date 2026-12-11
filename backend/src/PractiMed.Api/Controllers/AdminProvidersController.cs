using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Filters;
using PractiMed.Api.Payments;
using PractiMed.Api.Plans;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

/// <summary>
/// Provider management for the admin panel: the list, one provider in full, approval, suspension and
/// the manual plan change. Every mutation is permission-checked on the server, audited, and scoped to
/// a facility id the admin explicitly names; nothing here can be reached by a provider.
/// </summary>
[ApiController]
[Route("api/admin/providers")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "AdminOnly")]
public class AdminProvidersController : ControllerBase
{
    private readonly PractiMedDbContext _db;
    private readonly IAnalyticsService _analytics;

    public AdminProvidersController(PractiMedDbContext db, IAnalyticsService analytics)
    {
        _db = db;
        _analytics = analytics;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<AdminProviderListItemDto>>> List(
        [FromQuery] string? q,
        [FromQuery] string? status,
        [FromQuery] string? plan,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = pageSize is < 1 or > 50 ? 20 : pageSize;
        var now = DateTime.UtcNow;

        var query = _db.Facilities.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(f =>
                EF.Functions.Like(f.NameAr, $"%{term}%")
                || (f.OwnerUser != null && (EF.Functions.Like(f.OwnerUser.Email, $"%{term}%") || EF.Functions.Like(f.OwnerUser.FullName, $"%{term}%"))));
        }

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
        {
            var wanted = status.Trim();
            query = query.Where(f => f.ApprovalStatus == wanted);
        }

        if (!string.IsNullOrWhiteSpace(plan) && !string.Equals(plan, "All", StringComparison.OrdinalIgnoreCase))
        {
            var wanted = plan.Trim().ToLowerInvariant();
            query = wanted switch
            {
                "gold" => query.Where(f => f.Plan == PlanPolicy.Gold && (f.PlanExpiresAt == null || f.PlanExpiresAt > now)),
                "expired" => query.Where(f => f.Plan == PlanPolicy.Gold && f.PlanExpiresAt != null && f.PlanExpiresAt <= now),
                "free" => query.Where(f => f.Plan != PlanPolicy.Gold || (f.PlanExpiresAt != null && f.PlanExpiresAt <= now)),
                _ => query
            };
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page > totalPages)
        {
            page = totalPages;
        }

        var rows = await query
            .OrderByDescending(f => f.CreatedAt)
            .ThenBy(f => f.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new AdminProviderListItemDto(
                f.Id,
                f.NameAr,
                f.FacilityType.NameAr,
                f.Governorate.NameAr,
                f.CityArea,
                f.ApprovalStatus,
                f.IsActive,
                f.Plan,
                f.Plan == PlanPolicy.Gold && (f.PlanExpiresAt == null || f.PlanExpiresAt > now),
                f.PlanStartedAt,
                f.PlanExpiresAt,
                f.OwnerUser != null ? f.OwnerUser.FullName : "—",
                f.OwnerUser != null ? f.OwnerUser.Email : "—",
                f.OwnerUserId ?? 0,
                f.OwnerUser != null && f.OwnerUser.IsActive,
                f.Equipment.Count,
                f.TrainingOpportunities.Count,
                f.Articles.Count,
                f.CreatedAt,
                f.IsDemoData))
            .ToListAsync(ct);

        return Ok(new PagedResultDto<AdminProviderListItemDto>(rows, totalCount, page, pageSize, totalPages));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AdminProviderDetailDto>> Get(int id, CancellationToken ct)
    {
        var detail = await BuildDetailAsync(id, ct);
        return detail is null
            ? NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "المنشأة غير موجودة."))
            : Ok(detail);
    }

    [HttpPost("{id:int}/approval")]
    [RequireAntiforgery]
    [RequireAdminPermission(AdminPermissions.ProvidersApprove)]
    public async Task<ActionResult<AdminProviderDetailDto>> Decide(int id, ProviderApprovalRequest request, CancellationToken ct)
    {
        var decision = (request.Decision ?? string.Empty).Trim();
        var normalized = decision.ToLowerInvariant() switch
        {
            "approved" => "Approved",
            "rejected" => "Rejected",
            _ => null
        };

        if (normalized is null)
        {
            ModelState.AddModelError(nameof(request.Decision), "القرار يجب أن يكون Approved أو Rejected.");
            return ValidationProblem(ModelState);
        }

        var facility = await _db.Facilities.FirstOrDefaultAsync(f => f.Id == id, ct);
        if (facility is null)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "المنشأة غير موجودة."));
        }

        var previous = facility.ApprovalStatus;
        facility.ApprovalStatus = normalized;

        AdminAudit.Record(_db, HttpContext,
            normalized == "Approved" ? AdminAudit.ProviderApproved : AdminAudit.ProviderRejected,
            "facility", facility.Id,
            $"Approval status {previous} -> {normalized}. {request.Note}".Trim());

        await _db.SaveChangesAsync(ct);
        return Ok(await BuildDetailAsync(id, ct));
    }

    [HttpPost("{id:int}/suspension")]
    [RequireAntiforgery]
    [RequireAdminPermission(AdminPermissions.ProvidersManage)]
    public async Task<ActionResult<AdminProviderDetailDto>> Suspend(int id, ProviderSuspensionRequest request, CancellationToken ct)
    {
        var facility = await _db.Facilities.Include(f => f.OwnerUser).FirstOrDefaultAsync(f => f.Id == id, ct);
        if (facility is null)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "المنشأة غير موجودة."));
        }

        facility.IsActive = !request.Suspend;
        if (facility.OwnerUser is not null)
        {
            facility.OwnerUser.IsActive = !request.Suspend;
            if (request.Suspend)
            {
                // Kills every open portal cookie for that account on its next request.
                facility.OwnerUser.SecurityStamp = Guid.NewGuid().ToString("N");
            }
        }

        AdminAudit.Record(_db, HttpContext,
            request.Suspend ? AdminAudit.ProviderSuspended : AdminAudit.ProviderReactivated,
            "facility", facility.Id,
            $"{(request.Suspend ? "Suspended" : "Reactivated")}. {request.Note}".Trim());

        await _db.SaveChangesAsync(ct);
        return Ok(await BuildDetailAsync(id, ct));
    }

    /// <summary>
    /// Deletes the account behind a facility: the same removal a provider can do for himself, run by an
    /// admin instead, so a stale or junk provider does not need a hand-written SQL statement. Money
    /// records survive it unlinked, exactly as they do on the self-service path, and an open payment
    /// request blocks it.
    /// </summary>
    [HttpPost("{id:int}/deletion")]
    [RequireAntiforgery]
    [RequireAdminPermission(AdminPermissions.ProvidersManage)]
    public async Task<ActionResult> DeleteAccount(int id, CancellationToken ct)
    {
        var facility = await _db.Facilities.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct);
        if (facility is null)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "المنشأة غير موجودة."));
        }

        if (facility.OwnerUserId is not { } userId)
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "هذه المنشأة غير مرتبطة بحساب، فلا يوجد حساب لحذفه."));
        }

        // An admin account is managed from the admin team page, where its permissions are handled.
        if (await _db.AdminPermissions.AnyAsync(a => a.UserId == userId, ct))
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "هذا الحساب حساب إدارة. احذفه من صفحة فريق الإدارة، لا من هنا."));
        }

        var facilityIds = await _db.Facilities
            .Where(f => f.OwnerUserId == userId)
            .Select(f => f.Id)
            .ToListAsync(ct);

        var openRequests = await _db.PaymentRequests
            .CountAsync(
                p => p.FacilityId != null && facilityIds.Contains(p.FacilityId.Value)
                     && p.Status == PaymentStatus.Pending,
                ct);
        if (openRequests > 0)
        {
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Conflict",
                "لا يمكن حذف هذا الحساب الآن: لديه طلب دفع قيد المراجعة. بعد أن يُحسم الطلب يمكن حذفه."));
        }

        await using var transaction = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(ct)
            : null;

        // Written before the rows go, while the facility still exists to name.
        AdminAudit.Record(_db, HttpContext, AdminAudit.ProviderAccountDeleted, "facility", id,
            $"Deleted account {userId} with {facilityIds.Count} facility row(s).");
        await _db.SaveChangesAsync(ct);

        await _db.Reviews.Where(r => r.AuthorUserId == userId).ExecuteDeleteAsync(ct);
        await _db.Reviews
            .Where(r => r.TargetType == Review.TargetStudent && r.StudentUserId == userId)
            .ExecuteDeleteAsync(ct);

        foreach (var facilityId in facilityIds)
        {
            await _db.PaymentRequests
                .Where(p => p.FacilityId == facilityId)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(p => p.FacilityId, (int?)null)
                        .SetProperty(p => p.SubmittedByUserId, (int?)null),
                    ct);

            await _db.FacilityMetricTotals.Where(m => m.FacilityId == facilityId).ExecuteDeleteAsync(ct);
            await _db.Facilities.Where(f => f.Id == facilityId).ExecuteDeleteAsync(ct);
        }

        await _db.StudentProfiles.Where(p => p.UserId == userId).ExecuteDeleteAsync(ct);

        // The account's own rows go before the account. The confirmation row's foreign key is
        // restrictive in the database even though the model calls it a cascade, so a plain delete of
        // the user fails on FK_AccountConfirmations_Users; the same three deletes the provider's own
        // delete runs, in the same order.
        await _db.EmailCodeRequests.Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
        await _db.LoginThrottles.Where(t => t.UserId == userId).ExecuteDeleteAsync(ct);
        await _db.AccountConfirmations.Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
        await _db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync(ct);

        if (transaction is not null)
        {
            await transaction.CommitAsync(ct);
        }

        return NoContent();
    }

    /// <summary>
    /// The only path that writes a plan. A provider request model has no plan field, so no provider
    /// call can reach these columns; the dates are validated here and the change is logged twice:
    /// once in the subscription history the provider sees and once in the admin audit log.
    /// </summary>
    [HttpPost("{id:int}/plan")]
    [RequireAntiforgery]
    [RequireAdminPermission(AdminPermissions.SubscriptionsManage)]
    public async Task<ActionResult<AdminProviderDetailDto>> ChangePlan(int id, PlanUpdateRequest request, CancellationToken ct)
    {
        if (!PlanPolicy.TryNormalize(request.Plan, out var plan))
        {
            ModelState.AddModelError(nameof(request.Plan), "الباقة يجب أن تكون Free أو Gold.");
            return ValidationProblem(ModelState);
        }

        var facility = await _db.Facilities.Include(f => f.OwnerUser).FirstOrDefaultAsync(f => f.Id == id, ct);
        if (facility is null)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "المنشأة غير موجودة."));
        }

        var now = DateTime.UtcNow;
        DateTime? startsAt;
        DateTime? expiresAt;

        if (plan == PlanPolicy.Gold)
        {
            startsAt = ToUtc(request.StartsAt) ?? now;
            expiresAt = ToUtc(request.ExpiresAt);

            if (expiresAt is null)
            {
                ModelState.AddModelError(nameof(request.ExpiresAt), "تاريخ الانتهاء مطلوب لتفعيل باقة Gold.");
                return ValidationProblem(ModelState);
            }

            if (expiresAt <= startsAt)
            {
                ModelState.AddModelError(nameof(request.ExpiresAt), "تاريخ الانتهاء يجب أن يكون بعد تاريخ البداية.");
                return ValidationProblem(ModelState);
            }
        }
        else
        {
            // A downgrade keeps the history readable: the plan goes back to Free and the expiry is
            // closed at the moment of the change, so the predicate switches the features off at once.
            startsAt = facility.PlanStartedAt;
            expiresAt = now;
        }

        var fromPlan = facility.Plan;
        PlanActivation.Apply(
            _db,
            facility,
            plan,
            startsAt,
            expiresAt,
            request.Note,
            CurrentAdminId,
            User.FindFirstValue(ClaimTypes.Email),
            now);

        AdminAudit.Record(_db, HttpContext, AdminAudit.PlanChanged, "facility", facility.Id,
            $"{fromPlan} -> {plan}; start {startsAt:u}; expiry {expiresAt:u}. {request.Note}".Trim());

        await _db.SaveChangesAsync(ct);
        return Ok(await BuildDetailAsync(id, ct));
    }

    private int? CurrentAdminId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static DateTime? ToUtc(DateTime? value) => value?.Kind switch
    {
        null => null,
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.Value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
    };

    private async Task<AdminProviderDetailDto?> BuildDetailAsync(int id, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var facility = await _db.Facilities.AsNoTracking()
            .Include(f => f.FacilityType)
            .Include(f => f.Governorate)
            .Include(f => f.Contact)
            .Include(f => f.OwnerUser)
            .Include(f => f.Specialties).ThenInclude(s => s.Specialty)
            .FirstOrDefaultAsync(f => f.Id == id, ct);

        if (facility is null)
        {
            return null;
        }

        var summary = new AdminProviderListItemDto(
            facility.Id,
            facility.NameAr,
            facility.FacilityType.NameAr,
            facility.Governorate.NameAr,
            facility.CityArea,
            facility.ApprovalStatus,
            facility.IsActive,
            facility.Plan,
            PlanPolicy.IsGoldActive(facility.Plan, facility.PlanExpiresAt, now),
            facility.PlanStartedAt,
            facility.PlanExpiresAt,
            facility.OwnerUser?.FullName ?? "—",
            facility.OwnerUser?.Email ?? "—",
            facility.OwnerUserId ?? 0,
            facility.OwnerUser?.IsActive ?? false,
            await _db.Equipment.CountAsync(e => e.FacilityId == id, ct),
            await _db.TrainingOpportunities.CountAsync(t => t.FacilityId == id, ct),
            await _db.Articles.CountAsync(a => a.FacilityId == id, ct),
            facility.CreatedAt,
            facility.IsDemoData);

        var history = await _db.PlanChangeLogs.AsNoTracking()
            .Where(p => p.FacilityId == id)
            .OrderByDescending(p => p.Id)
            .Select(p => new PlanHistoryItemDto(p.Id, p.FromPlan, p.ToPlan, p.StartsAt, p.ExpiresAt, p.Note, p.ChangedByEmail, p.CreatedAt))
            .ToListAsync(ct);

        var payments = await _db.PaymentRequests.AsNoTracking()
            .Where(p => p.FacilityId == id)
            .OrderByDescending(p => p.SubmittedAt)
            .ToListAsync(ct);

        var planLogs = await _db.PlanChangeLogs.AsNoTracking()
            .Where(p => p.FacilityId == id)
            .ToListAsync(ct);

        var subscriptions = SubscriptionTimeline.Build(payments, planLogs);

        var articles = await _db.Articles.AsNoTracking()
            .Where(a => a.FacilityId == id)
            .OrderByDescending(a => a.UpdatedAt)
            .Select(a => new AdminArticleRowDto(
                a.Id, a.FacilityId, facility.NameAr, a.TitleAr, a.Slug, a.Status, a.SummaryAr,
                a.CreatedAt, a.UpdatedAt, a.PublishedAt, a.RejectionReason))
            .ToListAsync(ct);

        var metrics = await _analytics.ReadForAdminAsync(id, ct);

        return new AdminProviderDetailDto(
            summary,
            facility.DescriptionAr,
            facility.Contact?.PhoneNumber,
            facility.Contact?.WhatsAppNumber,
            facility.Contact?.Email,
            facility.WorkingHours,
            facility.PlanNote,
            facility.HighlightsAr,
            facility.Specialties.Select(s => s.Specialty.NameAr).OrderBy(n => n).ToList(),
            history,
            subscriptions,
            articles,
            metrics);
    }
}
