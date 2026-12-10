using System.ComponentModel.DataAnnotations;

namespace PractiMed.Api.DTOs;

public record ProviderPlanDto(
    string Plan,
    bool IsGold,
    DateTime? StartedAt,
    DateTime? ExpiresAt,
    string? Note,
    IReadOnlyList<PlanHistoryItemDto> History,
    IReadOnlyList<SubscriptionGroupDto> Subscriptions,
    // True when the facility ever held Gold, so a lapsed plan can keep read-only history
    // while a facility that never subscribed stays locked out of Gold-only pages.
    bool HadGold = false
);

public record ProviderArticleDto(
    int Id,
    string TitleAr,
    string Slug,
    string SummaryAr,
    string BodyAr,
    string Status,
    string? RejectionReason,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? SubmittedAt,
    DateTime? PublishedAt
);

public class ProviderArticleUpsertRequest
{
    [Required(ErrorMessage = "العنوان مطلوب.")]
    [StringLength(200, MinimumLength = 5, ErrorMessage = "العنوان يجب أن يكون بين ٥ و ٢٠٠ حرف.")]
    public string TitleAr { get; set; } = string.Empty;

    [Required(ErrorMessage = "الملخص مطلوب.")]
    [StringLength(400, MinimumLength = 20, ErrorMessage = "الملخص يجب أن يكون بين ٢٠ و ٤٠٠ حرف.")]
    public string SummaryAr { get; set; } = string.Empty;

    [Required(ErrorMessage = "النص مطلوب.")]
    [StringLength(20000, MinimumLength = 100, ErrorMessage = "نص المقال يجب أن يكون ١٠٠ حرف على الأقل.")]
    public string BodyAr { get; set; } = string.Empty;
}

public record ProviderMetricDto(
    byte Metric,
    string MetricNameAr,
    long Last7Days,
    long Last30Days,
    long Lifetime
);

public record ProviderAnalyticsDto(
    string Range,
    bool IsGold,
    DateOnly FromDate,
    DateOnly ToDate,
    IReadOnlyList<ProviderMetricDto> Metrics,
    int CommentsCount,
    int ArticlesCount,
    int PromotedCount,
    /// <summary>True for a facility that never had Gold: the payload carries no numbers at all.</summary>
    bool Locked = false,
    /// <summary>True when Gold expired: the numbers are saved history, not a live dashboard.</summary>
    bool IsReadOnlyHistory = false
);

public class PromotedTrainingRequest
{
    public bool IsPromoted { get; set; }
}

public record PublicArticleSummaryDto(
    int Id,
    string TitleAr,
    string Slug,
    string SummaryAr,
    DateTime? PublishedAt,
    string FacilityNameAr,
    int FacilityId,
    string GovernorateNameAr,
    bool FacilityIsGold
);

public record PublicArticleDetailDto(
    int Id,
    string TitleAr,
    string Slug,
    string SummaryAr,
    string BodyAr,
    DateTime? PublishedAt,
    string FacilityNameAr,
    int FacilityId,
    string FacilityTypeNameAr,
    string GovernorateNameAr,
    string CityArea,
    bool FacilityIsGold,
    string? FacilityPhone,
    string? FacilityWhatsApp
);

public class MetricEventRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "معرّف المنشأة مطلوب.")]
    public int FacilityId { get; set; }

    [Range(1, 6, ErrorMessage = "نوع الحدث غير صحيح.")]
    public byte Metric { get; set; }
}

/// <summary>One promoted facility on the first results page. Labelled, capped, and outside the organic count.</summary>
public record PromotedFacilityDto(
    int Id,
    string NameAr,
    string FacilityTypeNameAr,
    string GovernorateNameAr,
    string CityArea,
    string? CoverImageUrl,
    string LabelAr
);
