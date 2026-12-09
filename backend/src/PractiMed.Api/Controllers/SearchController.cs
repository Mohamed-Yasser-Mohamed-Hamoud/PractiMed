using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PractiMed.Api.DTOs;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

[ApiController]
[Route("api")]
[EnableRateLimiting("public-api")]
public class SearchController : ControllerBase
{
    private readonly ICatalogService _catalog;

    public SearchController(ICatalogService catalog)
    {
        _catalog = catalog;
    }

    [HttpGet("home")]
    [ProducesResponseType(typeof(HomeOverviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<HomeOverviewDto>> GetHomeOverview(CancellationToken ct)
    {
        var overview = await _catalog.GetHomeOverviewAsync(ct);
        return Ok(overview);
    }

    [HttpGet("search")]
    [ProducesResponseType(typeof(PagedResultDto<SearchResultItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResultDto<SearchResultItemDto>>> Search(
        [FromQuery] UnifiedSearchQueryParams query,
        CancellationToken ct)
    {
        var result = await _catalog.SearchAsync(query, ct);
        return Ok(result);
    }
}
