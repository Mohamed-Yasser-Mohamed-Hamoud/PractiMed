using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Filters;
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
                f.CreatedAt))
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
        facility.Plan = plan;
        if (plan == PlanPolicy.Gold)
        {
            facility.PlanStartedAt = startsAt;
        }
        facility.PlanExpiresAt = expiresAt;
        facility.PlanNote = string.IsNullOrWhiteSpace(request.Note) ? facility.PlanNote : request.Note.Trim();

        _db.PlanChangeLogs.Add(new PlanChangeLog
        {
            FacilityId = facility.Id,
            FromPlan = fromPlan,
            ToPlan = plan,
            StartsAt = startsAt,
            ExpiresAt = expiresAt,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            ChangedByUserId = CurrentAdminId,
            ChangedByEmail = User.FindFirstValue(ClaimTypes.Email),
            CreatedAt = now
        });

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
            facility.CreatedAt);

        var history = await _db.PlanChangeLogs.AsNoTracking()
            .Where(p => p.FacilityId == id)
            .OrderByDescending(p => p.Id)
            .Select(p => new PlanHistoryItemDto(p.Id, p.FromPlan, p.ToPlan, p.StartsAt, p.ExpiresAt, p.Note, p.ChangedByEmail, p.CreatedAt))
            .ToListAsync(ct);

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
            articles,
            metrics);
    }
}
