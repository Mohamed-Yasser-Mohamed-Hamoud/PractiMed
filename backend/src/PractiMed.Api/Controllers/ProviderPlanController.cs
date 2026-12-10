using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Plans;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

/// <summary>
/// The provider's own plan, read-only. There is deliberately no write: a provider can never upgrade
/// themselves, extend a date or change a plan through any request they can build.
/// </summary>
[ApiController]
[Route("api/provider")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "ProviderOnly")]
public class ProviderPlanController : ProviderControllerBase
{
    private readonly PractiMedDbContext _db;
    private readonly IAnalyticsService _analytics;

    public ProviderPlanController(PractiMedDbContext db, IAnalyticsService analytics)
    {
        _db = db;
        _analytics = analytics;
    }

    [HttpGet("plan")]
    public async Task<ActionResult<ProviderPlanDto>> Plan(CancellationToken ct)
    {
        var facility = await _db.Facilities.AsNoTracking()
            .Where(f => f.OwnerUserId == CurrentUserId)
            .Select(f => new { f.Id, f.Plan, f.PlanStartedAt, f.PlanExpiresAt, f.PlanNote })
            .FirstOrDefaultAsync(ct);

        if (facility is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        var history = await _db.PlanChangeLogs.AsNoTracking()
            .Where(p => p.FacilityId == facility.Id)
            .OrderByDescending(p => p.Id)
            .Select(p => new PlanHistoryItemDto(p.Id, p.FromPlan, p.ToPlan, p.StartsAt, p.ExpiresAt, p.Note, null, p.CreatedAt))
            .ToListAsync(ct);

        var payments = await _db.PaymentRequests.AsNoTracking()
            .Where(p => p.FacilityId == facility.Id)
            .OrderByDescending(p => p.SubmittedAt)
            .ToListAsync(ct);

        var planLogs = await _db.PlanChangeLogs.AsNoTracking()
            .Where(p => p.FacilityId == facility.Id)
            .ToListAsync(ct);

        var subscriptions = SubscriptionTimeline.Build(payments, planLogs);

        var hadGold = facility.Plan == PlanPolicy.Gold
            || planLogs.Any(p => p.ToPlan == PlanPolicy.Gold);

        return Ok(new ProviderPlanDto(
            facility.Plan,
            PlanPolicy.IsGoldActive(facility.Plan, facility.PlanExpiresAt),
            facility.PlanStartedAt,
            facility.PlanExpiresAt,
            facility.PlanNote,
            history,
            subscriptions,
            hadGold));
    }

    [HttpGet("analytics")]
    public async Task<ActionResult<ProviderAnalyticsDto>> Analytics([FromQuery] string? range, CancellationToken ct)
    {
        var facility = await _db.Facilities.AsNoTracking()
            .Where(f => f.OwnerUserId == CurrentUserId)
            .Select(f => new { f.Id, f.Plan, f.PlanExpiresAt })
            .FirstOrDefaultAsync(ct);

        if (facility is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        var isGold = PlanPolicy.IsGoldActive(facility.Plan, facility.PlanExpiresAt);

        // Gold is the only way into the numbers. A facility that never had it gets a locked answer with
        // nothing in it: no counters, no dates, no history. A facility whose Gold expired keeps the
        // history it already earned, marked read-only, so the panel never looks like a live dashboard.
        var hadGold = facility.Plan == PlanPolicy.Gold || await _db.PlanChangeLogs.AsNoTracking()
            .AnyAsync(p => p.FacilityId == facility.Id && p.ToPlan == PlanPolicy.Gold, ct);

        if (!isGold && !hadGold)
        {
            return Ok(new ProviderAnalyticsDto(
                string.IsNullOrWhiteSpace(range) ? "7" : range,
                false,
                DateOnly.MinValue,
                DateOnly.MinValue,
                Array.Empty<ProviderMetricDto>(),
                0,
                0,
                0,
                Locked: true));
        }

        var result = await _analytics.ReadAsync(facility.Id, isGold, range, ct);

        // The counts he asked to see beside the views: comments students left, articles the facility
        // published, and the trainings it is promoting. Read from the rows themselves, never estimated.
        var comments = await _db.Reviews.AsNoTracking()
            .CountAsync(r => r.FacilityId == facility.Id && r.TargetType == Review.TargetFacility, ct);
        var articles = await _db.Articles.AsNoTracking()
            .CountAsync(a => a.FacilityId == facility.Id, ct);
        var promoted = await _db.TrainingOpportunities.AsNoTracking()
            .CountAsync(t => t.FacilityId == facility.Id && t.IsPromoted, ct);

        return Ok(result with
        {
            CommentsCount = comments,
            ArticlesCount = articles,
            PromotedCount = promoted,
            IsReadOnlyHistory = !isGold
        });
    }
}
