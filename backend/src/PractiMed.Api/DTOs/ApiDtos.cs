using System.ComponentModel.DataAnnotations;

namespace PractiMed.Api.DTOs;

public record PagedResultDto<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
);

public record GovernorateDto(int Id, string NameAr, string NameEn, int SortOrder);

public record SpecialtyDto(int Id, string NameAr, string NameEn, string Slug, string IconName, int SortOrder);

public record EquipmentCategoryDto(int Id, string NameAr, string NameEn, string Slug);

public record FacilityTypeDto(int Id, string Code, string NameAr, string NameEn);

public record FacilityContactDto(
    string? PhoneNumber,
    string? WhatsAppNumber,
    string? Email,
    string? Website
);

public record MediaImageDto(
    int Id,
    string ImageUrl,
    string? AltText,
    bool IsPrimary
);

public record FacilitySummaryDto(
    int Id,
    string NameAr,
    string? NameEn,
    string FacilityTypeCode,
    string FacilityTypeNameAr,
    int GovernorateId,
    string GovernorateNameAr,
    string CityArea,
    string Address,
    string? CoverImageUrl,
    bool IsDemoData,
    int EquipmentCount,
    int TrainingCount,
    bool IsGold = false,
    IReadOnlyList<string>? SpecialtyNames = null
);

public record FacilityDetailDto(
    int Id,
    string NameAr,
    string? NameEn,
    string DescriptionAr,
    string? DescriptionEn,
    string FacilityTypeCode,
    string FacilityTypeNameAr,
    int GovernorateId,
    string GovernorateNameAr,
    string CityArea,
    string Address,
    string? WorkingHours,
    string? SupervisionPolicyAr,
    bool IsDemoData,
    FacilityContactDto? Contact,
    IReadOnlyList<MediaImageDto> Images,
    IReadOnlyList<string> AvailableSpecialties,
    IReadOnlyList<EquipmentSummaryDto> Equipment,
    IReadOnlyList<TrainingSummaryDto> TrainingOpportunities,
    bool IsGold = false,
    string? HighlightsAr = null
);

public record EquipmentSummaryDto(
    int Id,
    string NameAr,
    string? NameEn,
    int FacilityId,
    string FacilityNameAr,
    string FacilityTypeCode,
    string FacilityTypeNameAr,
    int GovernorateId,
    string GovernorateNameAr,
    string CityArea,
    int CategoryId,
    string CategoryNameAr,
    int SpecialtyId,
    string SpecialtyNameAr,
    bool IsAvailable,
    string AvailabilityLabelAr,
    bool IsSupervised,
    string? PrimaryImageUrl,
    bool IsDemoData,
    bool IsGold = false
);

public record EquipmentDetailDto(
    int Id,
    string NameAr,
    string? NameEn,
    string DescriptionAr,
    int FacilityId,
    string FacilityNameAr,
    string FacilityTypeNameAr,
    string GovernorateNameAr,
    string CityArea,
    string Address,
    int CategoryId,
    string CategoryNameAr,
    int SpecialtyId,
    string SpecialtyNameAr,
    bool IsAvailable,
    string AvailabilityLabelAr,
    bool IsSupervised,
    string SupervisionInfoAr,
    string UsageRequirementsAr,
    IReadOnlyList<string> Capabilities,
    IReadOnlyList<string> Applications,
    FacilityContactDto? Contact,
    IReadOnlyList<MediaImageDto> Images,
    IReadOnlyList<EquipmentSummaryDto> RelatedEquipment,
    bool IsDemoData,
    bool FacilityIsGold = false
);

public record TrainingSummaryDto(
    int Id,
    string TitleAr,
    string? TitleEn,
    int FacilityId,
    string FacilityNameAr,
    string FacilityTypeCode,
    string FacilityTypeNameAr,
    int GovernorateId,
    string GovernorateNameAr,
    string CityArea,
    int SpecialtyId,
    string SpecialtyNameAr,
    string? DurationAr,
    string? AttendanceModeAr,
    string? CertificateInfoAr,
    bool IsAvailable,
    bool IsSupervised,
    string? PrimaryImageUrl,
    bool IsDemoData,
    bool IsGold = false,
    bool IsPromoted = false,
    decimal? PriceEgp = null
);

public record TrainingDetailDto(
    int Id,
    string TitleAr,
    string? TitleEn,
    string DescriptionAr,
    int FacilityId,
    string FacilityNameAr,
    string FacilityTypeNameAr,
    string GovernorateNameAr,
    string CityArea,
    string Address,
    int SpecialtyId,
    string SpecialtyNameAr,
    string? EquipmentCoveredAr,
    IReadOnlyList<string> LearningObjectives,
    string SupervisionDetailsAr,
    string RequirementsAr,
    string? DurationAr,
    string? ScheduleAr,
    string? AttendanceModeAr,
    string? CertificateInfoAr,
    bool IsAvailable,
    bool IsSupervised,
    FacilityContactDto? Contact,
    IReadOnlyList<MediaImageDto> Images,
    IReadOnlyList<TrainingSummaryDto> RelatedTrainings,
    bool IsDemoData,
    bool FacilityIsGold = false,
    decimal? PriceEgp = null
);

public record SearchResultItemDto(
    string ItemType,
    int Id,
    string TitleAr,
    string SpecialtyNameAr,
    int SpecialtyId,
    int? CategoryId,
    string? CategoryNameAr,
    int FacilityId,
    string FacilityNameAr,
    string FacilityTypeNameAr,
    int GovernorateId,
    string GovernorateNameAr,
    string CityArea,
    string? BadgeTextAr,
    string? DurationAr,
    bool IsAvailable,
    bool IsSupervised,
    string? ImageUrl,
    bool IsDemoData,
    bool IsGold = false,
    bool IsPromoted = false,
    decimal? PriceEgp = null
);

/// <summary>
/// One search page plus the promoted block. The promoted facilities are outside Items on purpose:
/// they never change the organic total or the pagination, and they only appear on page one.
/// </summary>
public record SearchPageDto(
    IReadOnlyList<SearchResultItemDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages,
    IReadOnlyList<PromotedFacilityDto> Featured,
    IReadOnlyList<FacilitySummaryDto>? Facilities = null
);

public class PaginationQuery
{
    private const int MaxPageSize = 50;
    public int Page { get; set; } = 1;
    private int _pageSize = 12;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1 ? 12 : (value > MaxPageSize ? MaxPageSize : value);
    }
}

public class FacilityQueryParams : PaginationQuery
{
    public string? Q { get; set; }
    public int? GovernorateId { get; set; }
    public int? FacilityTypeId { get; set; }
    public int? SpecialtyId { get; set; }
}

public class EquipmentQueryParams : PaginationQuery
{
    public string? Q { get; set; }
    public int? GovernorateId { get; set; }
    public int? SpecialtyId { get; set; }
    public int? CategoryId { get; set; }
    public int? FacilityTypeId { get; set; }
    public bool? AvailableOnly { get; set; }
    public bool? SupervisedOnly { get; set; }
    public string? Sort { get; set; }
}

public class TrainingQueryParams : PaginationQuery
{
    public string? Q { get; set; }
    public int? GovernorateId { get; set; }
    public int? SpecialtyId { get; set; }
    public int? FacilityTypeId { get; set; }
    public bool? AvailableOnly { get; set; }
    public bool? SupervisedOnly { get; set; }
    public string? Sort { get; set; }
}

public class UnifiedSearchQueryParams : PaginationQuery
{
    /// <summary>Free-text query. Bounded so one request cannot hand the search a novel.</summary>
    [StringLength(120, ErrorMessage = "كلمة البحث طويلة جداً. الحد الأقصى ١٢٠ حرفاً.")]
    public string? Q { get; set; }

    [RegularExpression("^(all|training|equipment|facilities)$", ErrorMessage = "Type must be 'all', 'training', 'equipment' or 'facilities'.")]
    public string Type { get; set; } = "all";

    public int? GovernorateId { get; set; }
    public int? SpecialtyId { get; set; }
    public int? CategoryId { get; set; }
    public int? FacilityTypeId { get; set; }
    public bool? AvailableOnly { get; set; }
    public bool? SupervisedOnly { get; set; }
    public string? Sort { get; set; }
}

public record HomeOverviewDto(
    IReadOnlyList<SpecialtyDto> Specialties,
    IReadOnlyList<TrainingSummaryDto> FeaturedTrainings,
    IReadOnlyList<EquipmentSummaryDto> FeaturedEquipment,
    int TotalFacilitiesCount,
    int TotalEquipmentCount,
    int TotalTrainingCount
);

public record ApiErrorResponse(
    int StatusCode,
    string Title,
    string Detail,
    IDictionary<string, string[]>? Errors = null
);
