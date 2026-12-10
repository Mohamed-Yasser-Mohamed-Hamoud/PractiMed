using System.Security.Claims;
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
/// The admin team. Only a Super Admin may reach any of it, no request can create or promote a Super
/// Admin, and no admin can grant themselves a permission: the actor is always the signed-in account
/// and the target is always a different account id.
/// </summary>
[ApiController]
[Route("api/admin/team")]
[EnableRateLimiting("public-api")]
[Authorize(Policy = "SuperAdminOnly")]
public class AdminTeamController : ControllerBase
{
    private readonly PractiMedDbContext _db;
    private readonly IPasswordHasher<User> _hasher;

    public AdminTeamController(PractiMedDbContext db, IPasswordHasher<User> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminTeamMemberDto>>> List(CancellationToken ct)
    {
        var members = await _db.Users.AsNoTracking()
            .Where(u => u.Role.Name == AdminRoles.Admin || u.Role.Name == AdminRoles.SuperAdmin)
            .OrderBy(u => u.Role.Name == AdminRoles.SuperAdmin ? 0 : 1)
            .ThenBy(u => u.Id)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                Role = u.Role.Name,
                u.IsActive,
                u.CreatedAt,
                Permissions = _db.AdminPermissions.Where(p => p.UserId == u.Id).Select(p => p.Permission).ToList()
            })
            .ToListAsync(ct);

        return Ok(members.Select(m => new AdminTeamMemberDto(
            m.Id, m.FullName, m.Email, m.Role, m.IsActive, m.Permissions, m.CreatedAt)).ToList());
    }

    [HttpPost]
    [RequireAntiforgery]
    public async Task<ActionResult<AdminTeamMemberDto>> Create(AdminTeamCreateRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
        {
            return Conflict(new ApiErrorResponse(StatusCodes.Status409Conflict, "Conflict", "هذا البريد الإلكتروني مسجل بالفعل."));
        }

        if (!IsStrongPassword(request.Password))
        {
            ModelState.AddModelError(nameof(request.Password),
                "كلمة المرور يجب أن تحتوي على حرف كبير وحرف صغير ورقم ورمز، و١٢ حرفاً على الأقل.");
            return ValidationProblem(ModelState);
        }

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == AdminRoles.Admin, ct);
        if (role is null)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new ApiErrorResponse(
                StatusCodes.Status500InternalServerError, "Server Error", "دور Admin غير موجود في قاعدة البيانات."));
        }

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
        await _db.SaveChangesAsync(ct);

        var permissions = AdminPermissions.Normalize(request.Permissions);
        // An admin without a single section can sign in and reach nothing but the dead no-access page.
        // Sections are chosen at creation, so the account is useful from its first sign-in.
        if (permissions.Count == 0)
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest, "Bad Request",
                "اختر صلاحية واحدة على الأقل: حساب بلا صلاحيات يفتح لوحة الإدارة على صفحة «لا تملك صلاحية»."));
        }

        foreach (var permission in permissions)
        {
            _db.AdminPermissions.Add(new AdminPermission { UserId = user.Id, Permission = permission });
        }

        AdminAudit.Record(_db, HttpContext, AdminAudit.AdminCreated, "user", user.Id,
            $"{email} created with permissions: {string.Join(", ", permissions)}");
        await _db.SaveChangesAsync(ct);

        return Ok(new AdminTeamMemberDto(user.Id, user.FullName, user.Email, role.Name, user.IsActive, permissions, user.CreatedAt));
    }

    [HttpPut("{id:int}/permissions")]
    [RequireAntiforgery]
    public async Task<ActionResult<AdminTeamMemberDto>> UpdatePermissions(int id, AdminPermissionsUpdateRequest request, CancellationToken ct)
    {
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null || user.Role.Name == AdminRoles.Provider || user.Role.Name == AdminRoles.Student)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "حساب الإدارة غير موجود."));
        }

        if (user.Role.Name == AdminRoles.SuperAdmin)
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest, "Bad Request",
                "صلاحيات المدير الأعلى كاملة دائماً ولا يمكن تعديلها من هنا."));
        }

        var permissions = AdminPermissions.Normalize(request.Permissions);
        // The same rule as creation: an admin left with no sections can sign in and reach nothing.
        if (permissions.Count == 0)
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest, "Bad Request",
                "اختر صلاحية واحدة على الأقل: حساب بلا صلاحيات يفتح لوحة الإدارة على صفحة «لا تملك صلاحية»."));
        }

        var existing = await _db.AdminPermissions.Where(p => p.UserId == id).ToListAsync(ct);
        _db.AdminPermissions.RemoveRange(existing);
        foreach (var permission in permissions)
        {
            _db.AdminPermissions.Add(new AdminPermission { UserId = id, Permission = permission });
        }

        AdminAudit.Record(_db, HttpContext, AdminAudit.AdminPermissionsChanged, "user", id,
            $"Permissions set to: {string.Join(", ", permissions)}");
        await _db.SaveChangesAsync(ct);

        return Ok(new AdminTeamMemberDto(user.Id, user.FullName, user.Email, user.Role.Name, user.IsActive, permissions, user.CreatedAt));
    }

    [HttpPost("{id:int}/status")]
    [RequireAntiforgery]
    public async Task<ActionResult<AdminTeamMemberDto>> SetStatus(int id, AdminAccountStatusRequest request, CancellationToken ct)
    {
        var actorId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : 0;
        if (id == actorId)
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest, "Bad Request", "لا يمكنك تعطيل حسابك أنت."));
        }

        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null || user.Role.Name == AdminRoles.Provider || user.Role.Name == AdminRoles.Student)
        {
            return NotFound(new ApiErrorResponse(StatusCodes.Status404NotFound, "Not Found", "حساب الإدارة غير موجود."));
        }

        if (user.Role.Name == AdminRoles.SuperAdmin)
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest, "Bad Request", "لا يمكن تعطيل حساب المدير الأعلى."));
        }

        user.IsActive = request.IsActive;
        if (!request.IsActive)
        {
            user.SecurityStamp = Guid.NewGuid().ToString("N");
        }

        AdminAudit.Record(_db, HttpContext, AdminAudit.AdminStatusChanged, "user", id,
            request.IsActive ? "Account reactivated." : "Account deactivated.");
        await _db.SaveChangesAsync(ct);

        var permissions = await _db.AdminPermissions.AsNoTracking()
            .Where(p => p.UserId == id).Select(p => p.Permission).ToListAsync(ct);

        return Ok(new AdminTeamMemberDto(user.Id, user.FullName, user.Email, user.Role.Name, user.IsActive, permissions, user.CreatedAt));
    }

    private static bool IsStrongPassword(string password) =>
        password.Length >= 12
        && password.Any(char.IsUpper)
        && password.Any(char.IsLower)
        && password.Any(char.IsDigit)
        && password.Any(c => !char.IsLetterOrDigit(c));
}
