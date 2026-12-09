using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Entities;
using PractiMed.Api.Filters;
using PractiMed.Api.Plans;

namespace PractiMed.Api.Controllers;

/// <summary>
/// Sign-in for the admin panel. It shares the provider cookie scheme, so one session is one identity,
/// but the role check here accepts Admin and Super Admin only: a provider credential cannot open the
/// panel even with a hand-built request, and a public caller can never create an admin.
/// </summary>
[ApiController]
[Route("api/admin/auth")]
public class AdminAuthController : ControllerBase
{
    private readonly PractiMedDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly ILogger<AdminAuthController> _log;

    public AdminAuthController(PractiMedDbContext db, IPasswordHasher<User> hasher, ILogger<AdminAuthController> log)
    {
        _db = db;
        _hasher = hasher;
        _log = log;
    }

    [HttpGet("csrf")]
    [EnableRateLimiting("public-api")]
    [AllowAnonymous]
    public IActionResult Csrf([FromServices] Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { token = tokens.RequestToken });
    }

    [HttpPost("login")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<ActionResult<AdminMeDto>> Login(AdminLoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email, ct);

        var failure = Unauthorized(new ApiErrorResponse(
            StatusCodes.Status401Unauthorized,
            "Unauthorized",
            "البريد الإلكتروني أو كلمة المرور غير صحيحة."));

        var isAdminRole = user?.Role is not null
            && (user.Role.Name == AdminRoles.Admin || user.Role.Name == AdminRoles.SuperAdmin);

        if (user?.PasswordHash is null || !isAdminRole || !user.IsActive)
        {
            return failure;
        }

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            return failure;
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _hasher.HashPassword(user, request.Password);
            await _db.SaveChangesAsync(ct);
        }

        await SignInAsync(user, user.Role!.Name);
        _log.LogInformation("Admin {Email} signed in with role {Role}.", user.Email, user.Role.Name);

        return Ok(await BuildMeAsync(user.Id, ct));
    }

    [HttpPost("logout")]
    [EnableRateLimiting("public-api")]
    [Authorize(Policy = "AdminOnly")]
    [RequireAntiforgery]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [EnableRateLimiting("public-api")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<AdminMeDto>> Me(CancellationToken ct)
    {
        var idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idText, out var id))
        {
            return Unauthorized();
        }

        var me = await BuildMeAsync(id, ct);
        return me is null ? Unauthorized() : Ok(me);
    }

    private Task SignInAsync(User user, string roleName)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, roleName),
            new("sstamp", user.SecurityStamp ?? string.Empty)
        };

        var identity = new ClaimsIdentity(claims, Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(
            Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    private async Task<AdminMeDto?> BuildMeAsync(int userId, CancellationToken ct)
    {
        var user = await _db.Users.AsNoTracking().Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user?.Role is null)
        {
            return null;
        }

        if (user.Role.Name != AdminRoles.Admin && user.Role.Name != AdminRoles.SuperAdmin)
        {
            return null;
        }

        var isSuperAdmin = user.Role.Name == AdminRoles.SuperAdmin;
        var permissions = isSuperAdmin
            ? AdminPermissions.All
            : await _db.AdminPermissions.AsNoTracking()
                .Where(p => p.UserId == userId)
                .Select(p => p.Permission)
                .ToListAsync(ct);

        return new AdminMeDto(user.Id, user.FullName, user.Email, user.Role.Name, isSuperAdmin, permissions);
    }
}
