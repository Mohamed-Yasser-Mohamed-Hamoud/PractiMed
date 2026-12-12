using System.Security.Claims;
using PractiMed.Api.Data;
using PractiMed.Api.Entities;

namespace PractiMed.Api.Services;

/// <summary>
/// One shape for every audit row, so the log answers "who did what, to which record, and when"
/// without each controller inventing its own wording.
/// </summary>
public static class AdminAudit
{
    public const string ProviderApproved = "provider.approved";
    public const string ProviderRejected = "provider.rejected";
    public const string ProviderSuspended = "provider.suspended";
    public const string ProviderReactivated = "provider.reactivated";
    public const string ProviderAccountDeleted = "provider.deleted";
    public const string PlanChanged = "plan.changed";
    public const string ArticlePublished = "article.published";
    public const string ArticleRejected = "article.rejected";
    public const string StudentDeactivated = "student.deactivated";
    public const string StudentReactivated = "student.reactivated";
    public const string StudentAccountDeleted = "student.deleted";
    public const string AdminCreated = "admin.created";
    public const string AdminPermissionsChanged = "admin.permissions";
    public const string AdminStatusChanged = "admin.status";
    public const string SuperAdminBootstrapped = "admin.bootstrapped";
    public const string PasswordRecovered = "admin.password-recovered";
    public const string PasswordChanged = "admin.password-changed";
    public const string PaymentApproved = "payment.approved";
    public const string PaymentRejected = "payment.rejected";
    public const string PaymentSettingsChanged = "payment.settings";

    public static void Record(
        PractiMedDbContext db,
        HttpContext http,
        string action,
        string? targetType = null,
        int? targetId = null,
        string? details = null,
        int? actorUserId = null,
        string? actorEmail = null,
        string? actorRole = null)
    {
        var user = http.User;
        var idText = user.FindFirstValue(ClaimTypes.NameIdentifier);

        db.AdminAuditLogs.Add(new AdminAuditLog
        {
            ActorUserId = actorUserId ?? (int.TryParse(idText, out var id) ? id : null),
            ActorEmail = Truncate(actorEmail ?? user.FindFirstValue(ClaimTypes.Email) ?? "system", 200)!,
            ActorRole = Truncate(actorRole ?? user.FindFirstValue(ClaimTypes.Role) ?? "system", 50)!,
            Action = Truncate(action, 60)!,
            TargetType = Truncate(targetType, 40),
            TargetId = targetId,
            Details = Truncate(details, 500),
            IpAddress = Truncate(http.Connection.RemoteIpAddress?.ToString(), 45),
            CreatedAt = DateTime.UtcNow
        });
    }

    private static string? Truncate(string? value, int max) =>
        value is null ? null : (value.Length <= max ? value : value[..max]);
}
