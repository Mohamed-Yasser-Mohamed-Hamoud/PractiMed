using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PractiMed.Api.DTOs;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

[ApiController]
[Route("api/training")]
[EnableRateLimiting("public-api")]
public class TrainingController : ControllerBase
{
    private readonly ICatalogService _catalog;

    public TrainingController(ICatalogService catalog)
    {
        _catalog = catalog;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<TrainingSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<TrainingSummaryDto>>> GetTrainings(
        [FromQuery] TrainingQueryParams query,
        CancellationToken ct)
    {
        var result = await _catalog.GetTrainingsAsync(query, ct);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TrainingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TrainingDetailDto>> GetTrainingById(int id, CancellationToken ct)
    {
        var item = await _catalog.GetTrainingByIdAsync(id, ct);
        if (item is null)
        {
            return NotFound(new ApiErrorResponse(
                StatusCodes.Status404NotFound,
                "Not Found",
                $"فرصة التدريب رقم {id} غير موجودة أو غير متاحة حالياً."
            ));
        }

        return Ok(item);
    }
}
