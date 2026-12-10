using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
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
using PractiMed.Api.Services;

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
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdminAuthController> _log;

    public AdminAuthController(
        PractiMedDbContext db,
        IPasswordHasher<User> hasher,
        IConfiguration configuration,
        ILogger<AdminAuthController> log)
    {
        _db = db;
        _hasher = hasher;
        _configuration = configuration;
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

    /// <summary>
    /// What recovery can honestly do right now. The platform sends no email, so there is no
    /// "reset link" flow: recovery needs the operator key set as Admin:RecoveryToken in the
    /// hosting panel. The page uses this to say the truth instead of offering a dead form.
    /// </summary>
    [HttpGet("recovery")]
    [EnableRateLimiting("public-api")]
    [AllowAnonymous]
    public async Task<IActionResult> RecoveryStatus(CancellationToken ct)
    {
        var configured = !string.IsNullOrWhiteSpace(_configuration["Admin:RecoveryToken"]);
        var adminCount = await _db.Users
            .Where(u => u.Role != null
                && (u.Role.Name == AdminRoles.Admin || u.Role.Name == AdminRoles.SuperAdmin)
                && u.IsActive)
            .CountAsync(ct);

        return Ok(new AdminRecoveryStatusDto(configured, adminCount));
    }

    /// <summary>
    /// Sets a new password for an existing admin account using the operator recovery key.
    /// It behaves as if it does not exist unless Admin:RecoveryToken is configured, compares the
    /// key in constant time, refuses any non-admin account, and rotates the security stamp so every
    /// session issued with the old password stops working.
    /// </summary>
    [HttpPost("recover")]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<IActionResult> Recover(AdminRecoveryRequest request, CancellationToken ct)
    {
        var configuredToken = _configuration["Admin:RecoveryToken"];
        if (string.IsNullOrWhiteSpace(configuredToken))
        {
            return NotFound(new ApiErrorResponse(
                StatusCodes.Status404NotFound, "Not Found", "المسار المطلوب غير موجود."));
        }

        if (!FixedTimeEquals(configuredToken, request.RecoveryKey))
        {
            _log.LogWarning("Admin recovery was called with an invalid key from {Client}.",
                HttpContext.Connection.RemoteIpAddress);
            return Unauthorized(new ApiErrorResponse(
                StatusCodes.Status401Unauthorized, "Unauthorized", "مفتاح الاستعادة غير صحيح."));
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == email, ct);
        var isAdminRole = user?.Role is not null
            && (user.Role.Name == AdminRoles.Admin || user.Role.Name == AdminRoles.SuperAdmin);

        if (user is null || !isAdminRole || !user.IsActive)
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest, "Bad Request", "لا يوجد حساب إدارة نشط بهذا البريد الإلكتروني."));
        }

        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(request.ConfirmPassword), "كلمتا المرور غير متطابقتين.");
            return ValidationProblem(ModelState);
        }

        if (!IsStrongPassword(request.NewPassword))
        {
            ModelState.AddModelError(nameof(request.NewPassword),
                "كلمة المرور يجب أن تحتوي على حرف كبير وحرف صغير ورقم ورمز، و١٢ حرفاً على الأقل.");
            return ValidationProblem(ModelState);
        }

        user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");

        AdminAudit.Record(_db, HttpContext, AdminAudit.PasswordRecovered, "user", user.Id,
            "Password reset with the operator recovery key.", actorUserId: user.Id,
            actorEmail: user.Email, actorRole: user.Role!.Name);

        await _db.SaveChangesAsync(ct);
        _log.LogInformation("Admin {Email} reset its password with the recovery key.", user.Email);

        return Ok(new { recovered = true });
    }

    private static bool FixedTimeEquals(string expected, string actual)
    {
        var left = Encoding.UTF8.GetBytes(expected);
        var right = Encoding.UTF8.GetBytes(actual ?? string.Empty);
        return left.Length == right.Length && CryptographicOperations.FixedTimeEquals(left, right);
    }

    /// <summary>
    /// Changes the signed-in admin's own password. The current password is required, the new one must
    /// pass the same strength rules as recovery, and the security stamp is rotated so every session
    /// issued with the old password stops working, including this one.
    /// </summary>
    [HttpPost("change-password")]
    [EnableRateLimiting("provider-auth")]
    [Authorize(Policy = "AdminOnly")]
    [RequireAntiforgery]
    public async Task<IActionResult> ChangePassword(AdminChangePasswordRequest request, CancellationToken ct)
    {
        var idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idText, out var id))
        {
            return Unauthorized();
        }

        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null || !user.IsActive || user.Role is null || string.IsNullOrEmpty(user.PasswordHash))
        {
            return Unauthorized();
        }

        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword)
            == PasswordVerificationResult.Failed)
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest, "Bad Request", "كلمة المرور الحالية غير صحيحة."));
        }

        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(request.ConfirmPassword), "كلمتا المرور غير متطابقتين.");
            return ValidationProblem(ModelState);
        }

        if (!IsStrongPassword(request.NewPassword))
        {
            ModelState.AddModelError(nameof(request.NewPassword),
                "كلمة المرور يجب أن تحتوي على حرف كبير وحرف صغير ورقم ورمز، و١٢ حرفاً على الأقل.");
            return ValidationProblem(ModelState);
        }

        if (string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest, "Bad Request", "كلمة المرور الجديدة يجب أن تختلف عن الحالية."));
        }

        user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");

        AdminAudit.Record(_db, HttpContext, AdminAudit.PasswordChanged, "user", user.Id,
            "Password changed by the account owner.", actorUserId: user.Id,
            actorEmail: user.Email, actorRole: user.Role.Name);

        await _db.SaveChangesAsync(ct);
        _log.LogInformation("Admin {Email} changed its own password.", user.Email);

        await HttpContext.SignOutAsync();

        return Ok(new { changed = true });
    }

    private static bool IsStrongPassword(string password) =>
        password.Length >= 12
        && password.Any(char.IsUpper)
        && password.Any(char.IsLower)
        && password.Any(char.IsDigit)
        && password.Any(c => !char.IsLetterOrDigit(c));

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
