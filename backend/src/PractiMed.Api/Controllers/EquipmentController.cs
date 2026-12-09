using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PractiMed.Api.DTOs;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

[ApiController]
[Route("api/equipment")]
[EnableRateLimiting("public-api")]
public class EquipmentController : ControllerBase
{
    private readonly ICatalogService _catalog;

    public EquipmentController(ICatalogService catalog)
    {
        _catalog = catalog;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<EquipmentSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<EquipmentSummaryDto>>> GetEquipment(
        [FromQuery] EquipmentQueryParams query,
        CancellationToken ct)
    {
        var result = await _catalog.GetEquipmentAsync(query, ct);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EquipmentDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EquipmentDetailDto>> GetEquipmentById(int id, CancellationToken ct)
    {
        var item = await _catalog.GetEquipmentByIdAsync(id, ct);
        if (item is null)
        {
            return NotFound(new ApiErrorResponse(
                StatusCodes.Status404NotFound,
                "Not Found",
                $"الجهاز الطبي رقم {id} غير موجود أو غير متاح حالياً."
            ));
        }

        return Ok(item);
    }
}
