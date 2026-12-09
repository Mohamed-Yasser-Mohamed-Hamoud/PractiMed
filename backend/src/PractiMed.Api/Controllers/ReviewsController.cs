using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Filters;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

/// <summary>
/// Comments and ratings on a profile. Any signed-in account (student or facility) may comment on any
/// student or facility profile, and may leave more than one. Only the author can change or remove a
/// comment; anyone else gets the same 404 an unknown id gets, so ids cannot be probed.
/// </summary>
[ApiController]
[Route("api")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "SignedIn")]
public class ReviewsController : ControllerBase
{
    private readonly PractiMedDbContext _db;

    public ReviewsController(PractiMedDbContext db) => _db = db;

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Comments on a facility profile. Public, because the facility profile itself is public.</summary>
    [HttpGet("facilities/{facilityId:int}/reviews")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ProfileReviewsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProfileReviewsDto>> ForFacility(int facilityId, CancellationToken ct)
    {
        var exists = await _db.Facilities.AsNoTracking()
            .AnyAsync(f => f.Id == facilityId && f.IsActive, ct);
        if (!exists)
        {
            return NotFound(new ApiErrorResponse(
                StatusCodes.Status404NotFound,
                "Not Found",
                "المنشأة غير موجودة أو غير متاحة حالياً."));
        }

        var reviews = await _db.Reviews.AsNoTracking()
            .WithDisplayData()
            .Where(r => r.TargetType == Review.TargetFacility && r.FacilityId == facilityId)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .ToListAsync(ct);

        return Ok(new ProfileReviewsDto(
            ReviewMapping.AverageRating(reviews),
            reviews.Count,
            reviews.Select(r => r.ToDto(CurrentUserIdOrZero())).ToList()));
    }

    /// <summary>Comments on a student profile. Signed in only: student profiles are not public pages.</summary>
    [HttpGet("students/{studentId:int}/reviews")]
    [ProducesResponseType(typeof(ProfileReviewsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProfileReviewsDto>> ForStudent(int studentId, CancellationToken ct)
    {
        var reviews = await _db.Reviews.AsNoTracking()
            .WithDisplayData()
            .Where(r => r.TargetType == Review.TargetStudent && r.StudentUserId == studentId)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .ToListAsync(ct);

        return Ok(new ProfileReviewsDto(
            ReviewMapping.AverageRating(reviews),
            reviews.Count,
            reviews.Select(r => r.ToDto(CurrentUserId)).ToList()));
    }

    /// <summary>The comments this account wrote, so its author can edit or remove them.</summary>
    [HttpGet("reviews/mine")]
    [ProducesResponseType(typeof(IReadOnlyList<ReviewDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ReviewDto>>> Mine(CancellationToken ct)
    {
        var userId = CurrentUserId;
        var reviews = await _db.Reviews.AsNoTracking()
            .WithDisplayData()
            .Where(r => r.AuthorUserId == userId)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .ToListAsync(ct);

        return Ok(reviews.Select(r => r.ToDto(userId)).ToList());
    }

    [HttpPost("reviews")]
    [RequireAntiforgery]
    [ProducesResponseType(typeof(ReviewDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewDto>> Create(CreateReviewRequest request, CancellationToken ct)
    {
        var targetType = (request.TargetType ?? string.Empty).Trim();
        int? studentUserId = null;
        int? facilityId = null;

        if (string.Equals(targetType, Review.TargetStudent, StringComparison.OrdinalIgnoreCase))
        {
            var isStudent = await _db.StudentProfiles.AsNoTracking()
                .AnyAsync(p => p.UserId == request.TargetId && p.User.IsActive && p.User.Role.Name == "Student", ct);
            if (!isStudent)
            {
                return NotFound(new ApiErrorResponse(
                    StatusCodes.Status404NotFound,
                    "Not Found",
                    "ملف الطالب غير موجود."));
            }

            targetType = Review.TargetStudent;
            studentUserId = request.TargetId;
        }
        else if (string.Equals(targetType, Review.TargetFacility, StringComparison.OrdinalIgnoreCase))
        {
            var isFacility = await _db.Facilities.AsNoTracking()
                .AnyAsync(f => f.Id == request.TargetId && f.IsActive, ct);
            if (!isFacility)
            {
                return NotFound(new ApiErrorResponse(
                    StatusCodes.Status404NotFound,
                    "Not Found",
                    "المنشأة غير موجودة أو غير متاحة حالياً."));
            }

            targetType = Review.TargetFacility;
            facilityId = request.TargetId;
        }
        else
        {
            ModelState.AddModelError(nameof(request.TargetType), "نوع الملف يجب أن يكون Student أو Facility.");
            return ValidationProblem(ModelState);
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var review = new Review
        {
            TargetType = targetType,
            StudentUserId = studentUserId,
            FacilityId = facilityId,
            AuthorUserId = CurrentUserId,
            Rating = request.Rating,
            Note = request.Note.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Reviews.Add(review);
        await _db.SaveChangesAsync(ct);

        var saved = await _db.Reviews.AsNoTracking()
            .WithDisplayData()
            .FirstAsync(r => r.Id == review.Id, ct);

        return CreatedAtAction(nameof(Mine), null, saved.ToDto(CurrentUserId));
    }

    [HttpPut("reviews/{id:int}")]
    [RequireAntiforgery]
    [ProducesResponseType(typeof(ReviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewDto>> Update(int id, UpdateReviewRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var userId = CurrentUserId;
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, ct);

        // Someone else's comment is not "forbidden": it is not there, as far as this account can tell.
        if (review is null || review.AuthorUserId != userId)
        {
            return NotFound(new ApiErrorResponse(
                StatusCodes.Status404NotFound,
                "Not Found",
                "التعليق غير موجود."));
        }

        review.Rating = request.Rating;
        review.Note = request.Note.Trim();
        review.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var saved = await _db.Reviews.AsNoTracking()
            .WithDisplayData()
            .FirstAsync(r => r.Id == id, ct);

        return Ok(saved.ToDto(userId));
    }

    [HttpDelete("reviews/{id:int}")]
    [RequireAntiforgery]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var userId = CurrentUserId;
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (review is null || review.AuthorUserId != userId)
        {
            return NotFound(new ApiErrorResponse(
                StatusCodes.Status404NotFound,
                "Not Found",
                "التعليق غير موجود."));
        }

        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private int CurrentUserIdOrZero() =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
}
