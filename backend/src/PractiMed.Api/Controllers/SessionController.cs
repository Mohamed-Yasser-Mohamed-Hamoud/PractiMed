using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;

namespace PractiMed.Api.Controllers;

/// <summary>
/// Who is signed in, whichever account type it is. The public pages ask this to decide whether to
/// show a comment form, and it answers 200 either way so a signed-out visitor never sees an error.
/// </summary>
[ApiController]
[Route("api/auth")]
[EnableRateLimiting("public-api")]
public class SessionController : ControllerBase
{
    private readonly PractiMedDbContext _db;

    public SessionController(PractiMedDbContext db) => _db = db;

    /// <summary>
    /// The antiforgery token for any signed-in account type. One endpoint for every caller, so the
    /// portal, the student pages and the comment forms all send the same header.
    /// </summary>
    [HttpGet("csrf")]
    [AllowAnonymous]
    public IActionResult Csrf([FromServices] Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { token = tokens.RequestToken });
    }

    [HttpGet("me")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SessionMeDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SessionMeDto>> Me(CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Ok(new SessionMeDto(false, null));
        }

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Ok(new SessionMeDto(false, null));
        }

        var account = await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId && u.IsActive)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                Role = u.Role.Name,
                FacilityName = u.OwnedFacilities.Select(f => f.NameAr).FirstOrDefault()
            })
            .FirstOrDefaultAsync(ct);

        if (account is null)
        {
            return Ok(new SessionMeDto(false, null));
        }

        return Ok(new SessionMeDto(
            true,
            new SessionUserDto(account.Id, account.FullName, account.Role, account.FacilityName)));
    }
}
