using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Plans;
using PractiMed.Api.Filters;

namespace PractiMed.Api.Controllers;

/// <summary>
/// New accounts wait here until someone on the team confirms them. The account exists but cannot
/// sign in while its confirmation row is open, so a sign-up on its own never opens a working account.
/// </summary>
[ApiController]
[Route("api/admin/accounts")]
[Authorize(Policy = "AdminOnly")]
[RequireAdminPermission(AdminPermissions.ProvidersManage)]
public class AdminAccountsController : ControllerBase
{
    private readonly PractiMedDbContext _db;

    public AdminAccountsController(PractiMedDbContext db) => _db = db;

    public record PendingAccountDto(int UserId, string FullName, string Email, string? PhoneNumber, string Role, DateTime CreatedAt);

    [HttpGet("pending")]
    public async Task<ActionResult<IReadOnlyList<PendingAccountDto>>> Pending(CancellationToken ct)
    {
        var rows = await _db.AccountConfirmations.AsNoTracking()
            .Where(c => c.ConfirmedAt == null)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new PendingAccountDto(
                c.UserId, c.User.FullName, c.User.Email, c.User.PhoneNumber, c.User.Role.Name, c.CreatedAt))
            .ToListAsync(ct);

        return Ok(rows);
    }

    [HttpPost("{userId:int}/confirm")]
    [RequireAntiforgery]
    public async Task<IActionResult> Confirm(int userId, CancellationToken ct)
    {
        var row = await _db.AccountConfirmations.FirstOrDefaultAsync(c => c.UserId == userId && c.ConfirmedAt == null, ct);
        if (row is null)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "لا يوجد حساب بانتظار التأكيد بهذا الرقم."));
        }

        row.ConfirmedAt = DateTime.UtcNow;
        row.ConfirmedByUserId = int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var adminId) ? adminId : null;
        await _db.SaveChangesAsync(ct);

        return Ok(new { confirmed = true, userId });
    }
}
