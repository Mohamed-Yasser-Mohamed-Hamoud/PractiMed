using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

[ApiController]
[Route("api")]
[EnableRateLimiting("public-api")]
public class SearchController : ControllerBase
{
    private readonly ICatalogService _catalog;
    private readonly IAnalyticsService _analytics;

    public SearchController(ICatalogService catalog, IAnalyticsService analytics)
    {
        _catalog = catalog;
        _analytics = analytics;
    }

    [HttpGet("home")]
    [ProducesResponseType(typeof(HomeOverviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<HomeOverviewDto>> GetHomeOverview(CancellationToken ct)
    {
        var overview = await _catalog.GetHomeOverviewAsync(ct);
        return Ok(overview);
    }

    [HttpGet("search")]
    [ProducesResponseType(typeof(SearchPageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SearchPageDto>> Search(
        [FromQuery] UnifiedSearchQueryParams query,
        CancellationToken ct)
    {
        var result = await _catalog.SearchAsync(query, ct);

        // A promoted placement is also an appearance: the same hash and the same daily index mean a
        // refresh cannot inflate it, and a facility that is not Gold is never written here.
        foreach (var promoted in result.Featured)
        {
            await _analytics.RecordAsync(promoted.Id, FacilityMetricType.SearchAppearance, HttpContext, ct);
        }

        return Ok(result);
    }
}
