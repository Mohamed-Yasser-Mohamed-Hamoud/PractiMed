using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Plans;

namespace PractiMed.Api.Filters;

/// <summary>
/// Server-side permission check for admin actions. The role policy already keeps students and
/// providers out; this reads the account's granted permissions from the database on every call, so a
/// revoked permission takes effect on the next request instead of when a cookie is refreshed.
/// A Super Admin holds every permission implicitly and is never granted one by a request.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequireAdminPermissionAttribute : Attribute, IAsyncAuthorizationFilter
{
    public RequireAdminPermissionAttribute(string permission) => Permission = permission;

    public string Permission { get; }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new ObjectResult(new ApiErrorResponse(
                StatusCodes.Status401Unauthorized, "Unauthorized", "يجب تسجيل الدخول للوصول إلى لوحة الإدارة."))
            { StatusCode = StatusCodes.Status401Unauthorized };
            return;
        }

        var role = user.FindFirstValue(ClaimTypes.Role);
        if (role == AdminRoles.SuperAdmin)
        {
            return;
        }

        if (role != AdminRoles.Admin)
        {
            // A provider or a student with a hand-built request gets the same answer as a stranger.
            context.Result = new ObjectResult(new ApiErrorResponse(
                StatusCodes.Status404NotFound, "Not Found", "المسار المطلوب غير موجود."))
            { StatusCode = StatusCodes.Status404NotFound };
            return;
        }

        if (!int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            context.Result = new ObjectResult(new ApiErrorResponse(
                StatusCodes.Status401Unauthorized, "Unauthorized", "يجب تسجيل الدخول للوصول إلى لوحة الإدارة."))
            { StatusCode = StatusCodes.Status401Unauthorized };
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<PractiMedDbContext>();
        var allowed = await db.AdminPermissions.AsNoTracking()
            .AnyAsync(p => p.UserId == userId && p.Permission == Permission, context.HttpContext.RequestAborted);

        if (!allowed)
        {
            context.Result = new ObjectResult(new ApiErrorResponse(
                StatusCodes.Status403Forbidden, "Forbidden", "لا تملك صلاحية تنفيذ هذا الإجراء."))
            { StatusCode = StatusCodes.Status403Forbidden };
        }
    }
}
