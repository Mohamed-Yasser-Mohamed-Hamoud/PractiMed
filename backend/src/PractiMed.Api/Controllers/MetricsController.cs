using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

/// <summary>
/// The only write on the public surface besides reports: one small event. It is anonymous by nature,
/// answers 204 whether or not it counted, and every guard (approved, active, Gold, owner exclusion,
/// one row per visitor per day per metric) lives in the service, not in the caller.
/// </summary>
[ApiController]
[Route("api/metrics")]
[EnableRateLimiting("public-api")]
public class MetricsController : ControllerBase
{
    private readonly IAnalyticsService _analytics;

    public MetricsController(IAnalyticsService analytics) => _analytics = analytics;

    [HttpPost]
    public async Task<IActionResult> Record(MetricEventRequest request, CancellationToken ct)
    {
        if (!Enum.IsDefined(typeof(FacilityMetricType), request.Metric))
        {
            return NoContent();
        }

        await _analytics.RecordAsync(request.FacilityId, (FacilityMetricType)request.Metric, HttpContext, ct);
        return NoContent();
    }
}
