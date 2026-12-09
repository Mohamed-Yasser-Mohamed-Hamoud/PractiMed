using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PractiMed.Api.DTOs;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

[ApiController]
[Route("api/facilities")]
[EnableRateLimiting("public-api")]
public class FacilitiesController : ControllerBase
{
    private readonly ICatalogService _catalog;

    public FacilitiesController(ICatalogService catalog)
    {
        _catalog = catalog;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<FacilitySummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<FacilitySummaryDto>>> GetFacilities(
        [FromQuery] FacilityQueryParams query,
        CancellationToken ct)
    {
        var result = await _catalog.GetFacilitiesAsync(query, ct);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(FacilityDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FacilityDetailDto>> GetFacilityById(int id, CancellationToken ct)
    {
        var facility = await _catalog.GetFacilityByIdAsync(id, ct);
        if (facility is null)
        {
            return NotFound(new ApiErrorResponse(
                StatusCodes.Status404NotFound,
                "Not Found",
                $"المنشأة رقم {id} غير موجودة أو غير متاحة حالياً."
            ));
        }

        return Ok(facility);
    }
}
