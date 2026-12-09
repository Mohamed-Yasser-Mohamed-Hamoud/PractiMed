using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Services;

namespace PractiMed.Api.Controllers;

/// <summary>
/// Student profiles as another signed-in account sees them. Email and mobile are deliberately absent
/// from every response here: a student's contact details are never part of a profile someone else reads.
/// </summary>
[ApiController]
[Route("api/students")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "SignedIn")]
public class StudentsController : ControllerBase
{
    private const int MaxPageSize = 50;
    private readonly PractiMedDbContext _db;

    public StudentsController(PractiMedDbContext db) => _db = db;

    /// <summary>The picker a facility uses to choose the student it wants to comment on.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<StudentListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<StudentListItemDto>>> List(
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = _db.StudentProfiles.AsNoTracking()
            .Where(p => p.User.IsActive && p.User.Role.Name == "Student");

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(p =>
                EF.Functions.Like(p.User.FullName, $"%{term}%") ||
                EF.Functions.Like(p.University, $"%{term}%"));
        }

        var total = await query.CountAsync(ct);

        // One query for the page, one for the scores of exactly those students, so a long list
        // never turns into a query per row.
        var pageRows = await query
            .OrderBy(p => p.User.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.UserId,
                p.User.FullName,
                p.University,
                p.AcademicYear
            })
            .ToListAsync(ct);

        var ids = pageRows.Select(r => r.UserId).ToArray();
        var scores = await _db.Reviews.AsNoTracking()
            .Where(r => r.TargetType == Review.TargetStudent
                        && r.StudentUserId != null
                        && ids.Contains(r.StudentUserId.Value)
                        && r.Rating != null)
            .GroupBy(r => r.StudentUserId!.Value)
            .Select(g => new { StudentUserId = g.Key, Average = g.Average(r => r.Rating!.Value), Count = g.Count() })
            .ToListAsync(ct);

        var scoreById = scores.ToDictionary(s => s.StudentUserId, s => s);

        var items = pageRows
            .Select(r =>
            {
                scoreById.TryGetValue(r.UserId, out var score);
                return new StudentListItemDto(
                    r.UserId,
                    r.FullName,
                    r.University,
                    r.AcademicYear,
                    score is null ? null : Math.Round(score.Average, 1),
                    score?.Count ?? 0);
            })
            .ToList();

        return Ok(new PagedResultDto<StudentListItemDto>(
            items,
            total,
            page,
            pageSize,
            (int)Math.Ceiling(total / (double)pageSize)));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(StudentProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentProfileDto>> Get(int id, CancellationToken ct)
    {
        var student = await _db.StudentProfiles.AsNoTracking()
            .Where(p => p.UserId == id && p.User.IsActive && p.User.Role.Name == "Student")
            .Select(p => new { p.UserId, p.User.FullName, p.University, p.AcademicYear })
            .FirstOrDefaultAsync(ct);

        if (student is null)
        {
            return NotFound(new ApiErrorResponse(
                StatusCodes.Status404NotFound,
                "Not Found",
                "ملف الطالب غير موجود."));
        }

        var reviews = await _db.Reviews.AsNoTracking()
            .WithDisplayData()
            .Where(r => r.TargetType == Review.TargetStudent && r.StudentUserId == id)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .ToListAsync(ct);

        var currentUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

        return Ok(new StudentProfileDto(
            student.UserId,
            student.FullName,
            student.University,
            student.AcademicYear,
            ReviewMapping.AverageRating(reviews),
            reviews.Count,
            reviews.Select(r => r.ToDto(currentUserId)).ToList()));
    }
}
