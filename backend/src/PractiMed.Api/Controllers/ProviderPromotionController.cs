using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Filters;
using PractiMed.Api.Plans;

namespace PractiMed.Api.Controllers;

/// <summary>
/// Promoted training: a Gold provider may mark up to three of its own trainings. The flag lives on
/// the row and is ignored whenever the plan is not active, so a lapse hides the label and a renewal
/// brings the same selections back without re-editing anything.
/// </summary>
[ApiController]
[Route("api/provider/training")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "ProviderOnly")]
public class ProviderPromotionController : ProviderControllerBase
{
    public const int MaxPromotedTrainings = 3;

    private readonly PractiMedDbContext _db;

    public ProviderPromotionController(PractiMedDbContext db) => _db = db;

    [HttpPut("{id:int}/promotion")]
    [RequireAntiforgery]
    public async Task<IActionResult> SetPromotion(int id, PromotedTrainingRequest request, CancellationToken ct)
    {
        var facility = await _db.Facilities.AsNoTracking()
            .Where(f => f.OwnerUserId == CurrentUserId)
            .Select(f => new { f.Id, f.Plan, f.PlanExpiresAt })
            .FirstOrDefaultAsync(ct);

        if (facility is null)
        {
            return NotFoundArabic("لا توجد منشأة مرتبطة بهذا الحساب.");
        }

        if (!PlanPolicy.IsGoldActive(facility.Plan, facility.PlanExpiresAt))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse(
                StatusCodes.Status403Forbidden, "Forbidden",
                "ترويج التدريبات متاح في باقة Gold فقط."));
        }

        var training = await _db.TrainingOpportunities
            .FirstOrDefaultAsync(t => t.Id == id && t.FacilityId == facility.Id, ct);
        if (training is null)
        {
            return NotFoundArabic("هذه الفرصة التدريبية غير موجودة أو لا تخص منشأتك.");
        }

        if (request.IsPromoted)
        {
            var promoted = await _db.TrainingOpportunities
                .CountAsync(t => t.FacilityId == facility.Id && t.IsPromoted && t.Id != id, ct);
            if (promoted >= MaxPromotedTrainings)
            {
                return Conflict(new ApiErrorResponse(
                    StatusCodes.Status409Conflict, "Conflict",
                    $"الحد الأقصى {MaxPromotedTrainings} تدريبات مروّجة. أزل الترويج عن أحدها أولاً."));
            }
        }

        training.IsPromoted = request.IsPromoted;
        await _db.SaveChangesAsync(ct);

        return Ok(new { training.Id, training.IsPromoted, MaxPromoted = MaxPromotedTrainings });
    }
}
