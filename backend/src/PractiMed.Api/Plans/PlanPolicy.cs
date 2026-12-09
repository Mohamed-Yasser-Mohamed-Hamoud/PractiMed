namespace PractiMed.Api.Plans;

/// <summary>
/// The one place the Gold predicate lives. Every Gold read (badge, featured placement, articles,
/// analytics, premium layout) asks this, so an expiry switches all of them off on the next request
/// with no background worker and nothing to schedule.
/// </summary>
public static class PlanPolicy
{
    public const string Free = "Free";
    public const string Gold = "Gold";

    public static bool IsGoldActive(string? plan, DateTime? expiresAtUtc, DateTime nowUtc) =>
        string.Equals(plan, Gold, StringComparison.OrdinalIgnoreCase)
        && (expiresAtUtc is null || expiresAtUtc.Value > nowUtc);

    public static bool IsGoldActive(string? plan, DateTime? expiresAtUtc) =>
        IsGoldActive(plan, expiresAtUtc, DateTime.UtcNow);

    /// <summary>Canonical plan value, so a hand-written request can never invent a third plan.</summary>
    public static bool TryNormalize(string? plan, out string normalized)
    {
        normalized = Free;
        if (string.Equals(plan, Gold, StringComparison.OrdinalIgnoreCase))
        {
            normalized = Gold;
            return true;
        }

        if (string.Equals(plan, Free, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }
}

public static class AdminRoles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Admin = "Admin";
    public const string Provider = "Provider";
    public const string Student = "Student";
}

/// <summary>
/// The admin permission set. A permission is granted per account and checked on the server for every
/// admin action; a Super Admin holds all of them implicitly and is the only role that may manage the team.
/// </summary>
public static class AdminPermissions
{
    public const string ProvidersApprove = "providers.approve";
    public const string ProvidersManage = "providers.manage";
    public const string SubscriptionsManage = "subscriptions.manage";
    public const string ArticlesReview = "articles.review";
    public const string StatisticsView = "statistics.view";

    public static readonly IReadOnlyList<string> All = new[]
    {
        ProvidersApprove,
        ProvidersManage,
        SubscriptionsManage,
        ArticlesReview,
        StatisticsView
    };

    public static bool IsKnown(string permission) =>
        All.Contains(permission, StringComparer.Ordinal);

    public static IReadOnlyList<string> Normalize(IEnumerable<string>? permissions) =>
        (permissions ?? Array.Empty<string>())
            .Where(IsKnown)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToList();
}

public static class ArticleStatus
{
    public const string Draft = "Draft";
    public const string PendingReview = "PendingReview";
    public const string Published = "Published";
    public const string Rejected = "Rejected";

    public static bool IsKnown(string? status) =>
        status is Draft or PendingReview or Published or Rejected;
}
