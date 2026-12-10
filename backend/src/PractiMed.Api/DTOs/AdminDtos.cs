using System.ComponentModel.DataAnnotations;

namespace PractiMed.Api.DTOs;

public record AdminMeDto(
    int UserId,
    string FullName,
    string Email,
    string Role,
    bool IsSuperAdmin,
    IReadOnlyList<string> Permissions
);

public class AdminLoginRequest
{
    [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور مطلوبة.")]
    public string Password { get; set; } = string.Empty;
}

public record AdminSetupStatusDto(bool SetupRequired, bool BootstrapConfigured);

public class AdminSetupRequest
{
    [Required(ErrorMessage = "الاسم مطلوب.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "الاسم يجب أن يكون بين ٣ و ١٥٠ حرفاً.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    [StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور مطلوبة.")]
    [StringLength(100, MinimumLength = 12, ErrorMessage = "كلمة مرور المدير يجب أن تكون ١٢ حرفاً على الأقل.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "رمز التهيئة مطلوب.")]
    [StringLength(200)]
    public string BootstrapToken { get; set; } = string.Empty;
}

public class AdminTeamCreateRequest
{
    [Required(ErrorMessage = "الاسم مطلوب.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "الاسم يجب أن يكون بين ٣ و ١٥٠ حرفاً.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    [StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور مطلوبة.")]
    [StringLength(100, MinimumLength = 12, ErrorMessage = "كلمة المرور يجب أن تكون ١٢ حرفاً على الأقل.")]
    public string Password { get; set; } = string.Empty;

    public string[] Permissions { get; set; } = Array.Empty<string>();
}

public class AdminPermissionsUpdateRequest
{
    public string[] Permissions { get; set; } = Array.Empty<string>();
}

public class AdminAccountStatusRequest
{
    public bool IsActive { get; set; }
}

public record AdminTeamMemberDto(
    int UserId,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    IReadOnlyList<string> Permissions,
    DateTime CreatedAt
);

public record AdminProviderListItemDto(
    int FacilityId,
    string NameAr,
    string FacilityTypeNameAr,
    string GovernorateNameAr,
    string CityArea,
    string ApprovalStatus,
    bool IsActive,
    string Plan,
    bool IsGoldActive,
    DateTime? PlanStartedAt,
    DateTime? PlanExpiresAt,
    string OwnerName,
    string OwnerEmail,
    int OwnerUserId,
    bool OwnerIsActive,
    int EquipmentCount,
    int TrainingCount,
    int ArticleCount,
    DateTime CreatedAt,
    bool IsDemoData = false
);

public record AdminProviderDetailDto(
    AdminProviderListItemDto Summary,
    string DescriptionAr,
    string? ContactPhone,
    string? ContactWhatsApp,
    string? ContactEmail,
    string? WorkingHours,
    string? PlanNote,
    string? HighlightsAr,
    IReadOnlyList<string> Specialties,
    IReadOnlyList<PlanHistoryItemDto> SubscriptionHistory,
    IReadOnlyList<SubscriptionGroupDto> Subscriptions,
    IReadOnlyList<AdminArticleRowDto> Articles,
    IReadOnlyList<AdminMetricRowDto> Metrics
);

/// <summary>One step of a subscription, dated: the request, the decision, the activation.</summary>
public record SubscriptionStepDto(string Label, DateTime At, string? Detail);

/// <summary>One subscription as a history: what was asked for, and what happened to it.</summary>
public record SubscriptionGroupDto(
    string Plan,
    string FromPlan,
    string? ToPlan,
    DateTime? RequestedAt,
    DateTime? StartsAt,
    DateTime? ExpiresAt,
    decimal? Amount,
    string? Currency,
    string? Reference,
    string Status,
    IReadOnlyList<SubscriptionStepDto> Steps);

public record PlanHistoryItemDto(
    long Id,
    string FromPlan,
    string ToPlan,
    DateTime? StartsAt,
    DateTime? ExpiresAt,
    string? Note,
    string? ChangedByEmail,
    DateTime CreatedAt
);

public class PlanUpdateRequest
{
    [Required(ErrorMessage = "الباقة مطلوبة.")]
    public string Plan { get; set; } = string.Empty;

    public DateTime? StartsAt { get; set; }
    public DateTime? ExpiresAt { get; set; }

    [StringLength(300, ErrorMessage = "الملاحظة أطول من الحد المسموح.")]
    public string? Note { get; set; }
}

public class ProviderApprovalRequest
{
    /// <summary>"Approved" or "Rejected".</summary>
    [Required(ErrorMessage = "القرار مطلوب.")]
    public string Decision { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Note { get; set; }
}

public class ProviderSuspensionRequest
{
    public bool Suspend { get; set; }

    [StringLength(300)]
    public string? Note { get; set; }
}

public record AdminArticleRowDto(
    int Id,
    int FacilityId,
    string FacilityNameAr,
    string TitleAr,
    string Slug,
    string Status,
    string SummaryAr,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? PublishedAt,
    string? RejectionReason
);

public class ArticleReviewRequest
{
    /// <summary>"Publish" or "Reject".</summary>
    [Required(ErrorMessage = "القرار مطلوب.")]
    public string Decision { get; set; } = string.Empty;

    [StringLength(400)]
    public string? Reason { get; set; }
}

/// <summary>Counts for the sidebar badges: what is waiting for an admin in each section.</summary>
public record AdminNotificationsDto(
    int PendingPayments,
    int PendingApprovals,
    int PendingArticles);

public record AdminDashboardDto(
    int TotalFacilities,
    int ApprovedFacilities,
    int PendingApprovals,
    int SuspendedFacilities,
    int GoldFacilities,
    int ExpiringSoon,
    int TotalProviders,
    int TotalStudents,
    int TotalEquipment,
    int TotalTraining,
    int TotalArticles,
    int PendingArticles,
    int AdminCount,
    IReadOnlyList<AdminRecentActivityDto> RecentActivity
);

public record AdminRecentActivityDto(
    long Id,
    string ActorEmail,
    string Action,
    string? TargetType,
    int? TargetId,
    string? Details,
    DateTime CreatedAt
);

public record AdminAuditEntryDto(
    long Id,
    string ActorEmail,
    string ActorRole,
    string Action,
    string? TargetType,
    int? TargetId,
    string? Details,
    string? IpAddress,
    DateTime CreatedAt
);

public record AdminMetricRowDto(byte Metric, string MetricNameAr, long Total, long Last30Days);

public record AdminStudentRowDto(
    int UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    bool IsActive,
    DateTime CreatedAt
);

public record AdminRecoveryStatusDto(bool RecoveryConfigured, int ActiveAdminCount);

public class AdminRecoveryRequest
{
    [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "مفتاح الاستعادة مطلوب.")]
    public string RecoveryKey { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور الجديدة مطلوبة.")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}


/// <summary>Changing your own password while signed in. The current password is the proof of identity.</summary>
public class AdminChangePasswordRequest
{
    [Required(ErrorMessage = "كلمة المرور الحالية مطلوبة.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور الجديدة مطلوبة.")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
