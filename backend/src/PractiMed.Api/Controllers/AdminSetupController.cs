using System.Security.Cryptography;
using System.Text;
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
/// The one-time provisioning of the first Super Admin, with no credential anywhere in the repository.
///
/// The operator sets Admin__BootstrapToken in the hosting panel (a long random value), opens the
/// setup screen and creates the account with a password they choose. The endpoint:
///   - does not exist unless Admin__BootstrapToken is configured (404 otherwise);
///   - requires that token on every call, compared in constant time;
///   - refuses as soon as a Super Admin exists, so it can never mint a second one;
///   - is rate limited like sign-in and needs an antiforgery token.
/// There is no public admin registration anywhere else, and this route can create exactly one account.
/// </summary>
[ApiController]
[Route("api/admin/setup")]
public class AdminSetupController : ControllerBase
{
    private readonly PractiMedDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdminSetupController> _log;

    public AdminSetupController(
        PractiMedDbContext db,
        IPasswordHasher<User> hasher,
        IConfiguration configuration,
        ILogger<AdminSetupController> log)
    {
        _db = db;
        _hasher = hasher;
        _configuration = configuration;
        _log = log;
    }

    [HttpGet("status")]
    [EnableRateLimiting("public-api")]
    [AllowAnonymous]
    public async Task<ActionResult<AdminSetupStatusDto>> Status(CancellationToken ct)
    {
        var configured = !string.IsNullOrWhiteSpace(_configuration["Admin:BootstrapToken"]);
        var superAdminExists = await SuperAdminExistsAsync(ct);
        return Ok(new AdminSetupStatusDto(configured && !superAdminExists, configured));
    }

    [HttpPost]
    [EnableRateLimiting("provider-auth")]
    [AllowAnonymous]
    [RequireAntiforgery]
    public async Task<ActionResult<AdminSetupStatusDto>> CreateSuperAdmin(AdminSetupRequest request, CancellationToken ct)
    {
        var configuredToken = _configuration["Admin:BootstrapToken"];

        // Without a configured token this route behaves as if it does not exist.
        if (string.IsNullOrWhiteSpace(configuredToken))
        {
            return NotFound(new ApiErrorResponse(
                StatusCodes.Status404NotFound, "Not Found", "المسار المطلوب غير موجود."));
        }

        if (!FixedTimeEquals(configuredToken, request.BootstrapToken))
        {
            _log.LogWarning("Admin setup was called with an invalid bootstrap token from {Client}.", HttpContext.Connection.RemoteIpAddress);
            return Unauthorized(new ApiErrorResponse(
                StatusCodes.Status401Unauthorized, "Unauthorized", "رمز التهيئة غير صحيح."));
        }

        if (await SuperAdminExistsAsync(ct))
        {
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Conflict",
                "تم تهيئة حساب المدير الأعلى بالفعل. استخدم شاشة الدخول، أو أعد تعيين كلمة المرور من قاعدة البيانات."));
        }

        if (!IsStrongPassword(request.Password))
        {
            ModelState.AddModelError(nameof(request.Password),
                "كلمة المرور يجب أن تحتوي على حرف كبير وحرف صغير ورقم ورمز، و١٢ حرفاً على الأقل.");
            return ValidationProblem(ModelState);
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
        {
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict, "Conflict", "هذا البريد الإلكتروني مسجل بالفعل."));
        }

        var role = await EnsureRoleAsync(AdminRoles.SuperAdmin, "المدير الأعلى للمنصة", ct);

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            RoleId = role.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString("N")
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        AdminAudit.Record(_db, HttpContext, AdminAudit.SuperAdminBootstrapped, "admin", null,
            $"Initial Super Admin provisioned for {email}.", actorUserId: null, actorEmail: email, actorRole: AdminRoles.SuperAdmin);
        await _db.SaveChangesAsync(ct);

        _log.LogWarning("Initial Super Admin {Email} was provisioned through the guarded setup endpoint.", email);

        return Ok(new AdminSetupStatusDto(false, true));
    }

    private Task<bool> SuperAdminExistsAsync(CancellationToken ct) =>
        _db.Users.AnyAsync(u => u.Role.Name == AdminRoles.SuperAdmin, ct);

    private async Task<Role> EnsureRoleAsync(string name, string description, CancellationToken ct)
    {
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == name, ct);
        if (role is not null)
        {
            return role;
        }

        role = new Role { Name = name, Description = description };
        _db.Roles.Add(role);
        await _db.SaveChangesAsync(ct);
        return role;
    }

    private static bool FixedTimeEquals(string expected, string actual)
    {
        var left = Encoding.UTF8.GetBytes(expected);
        var right = Encoding.UTF8.GetBytes(actual ?? string.Empty);
        return left.Length == right.Length && CryptographicOperations.FixedTimeEquals(left, right);
    }

    private static bool IsStrongPassword(string password) =>
        password.Length >= 12
        && password.Any(char.IsUpper)
        && password.Any(char.IsLower)
        && password.Any(char.IsDigit)
        && password.Any(c => !char.IsLetterOrDigit(c));
}
