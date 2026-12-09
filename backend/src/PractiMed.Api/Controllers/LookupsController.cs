using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PractiMed.Api.DTOs;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

[ApiController]
[Route("api")]
[EnableRateLimiting("public-api")]
[ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
public class LookupsController : ControllerBase
{
    private readonly ICatalogService _catalog;

    public LookupsController(ICatalogService catalog)
    {
        _catalog = catalog;
    }

    [HttpGet("governorates")]
    [ProducesResponseType(typeof(IReadOnlyList<GovernorateDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GovernorateDto>>> GetGovernorates(CancellationToken ct)
    {
        var items = await _catalog.GetGovernoratesAsync(ct);
        return Ok(items);
    }

    [HttpGet("specialties")]
    [ProducesResponseType(typeof(IReadOnlyList<SpecialtyDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SpecialtyDto>>> GetSpecialties(CancellationToken ct)
    {
        var items = await _catalog.GetSpecialtiesAsync(ct);
        return Ok(items);
    }

    [HttpGet("equipment-categories")]
    [ProducesResponseType(typeof(IReadOnlyList<EquipmentCategoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EquipmentCategoryDto>>> GetEquipmentCategories(CancellationToken ct)
    {
        var items = await _catalog.GetEquipmentCategoriesAsync(ct);
        return Ok(items);
    }

    [HttpGet("facility-types")]
    [ProducesResponseType(typeof(IReadOnlyList<FacilityTypeDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacilityTypeDto>>> GetFacilityTypes(CancellationToken ct)
    {
        var items = await _catalog.GetFacilityTypesAsync(ct);
        return Ok(items);
    }
}
