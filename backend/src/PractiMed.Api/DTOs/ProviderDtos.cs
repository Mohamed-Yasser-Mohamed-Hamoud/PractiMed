using System.ComponentModel.DataAnnotations;

namespace PractiMed.Api.DTOs;

public class RegisterProviderRequest
{
    [Required(ErrorMessage = "الاسم مطلوب.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "الاسم يجب أن يكون بين ٣ و ١٥٠ حرفاً.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    [StringLength(200, ErrorMessage = "البريد الإلكتروني أطول من الحد المسموح.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور مطلوبة.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "كلمة المرور يجب أن تكون ٨ أحرف على الأقل.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "اسم المنشأة مطلوب.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "اسم المنشأة يجب أن يكون بين ٣ و ٢٠٠ حرف.")]
    public string FacilityNameAr { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "نوع المنشأة مطلوب.")]
    public int FacilityTypeId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "المحافظة مطلوبة.")]
    public int GovernorateId { get; set; }

    [Required(ErrorMessage = "المدينة أو المنطقة مطلوبة.")]
    [StringLength(120, ErrorMessage = "المدينة أو المنطقة أطول من الحد المسموح.")]
    public string CityArea { get; set; } = string.Empty;

    [Required(ErrorMessage = "العنوان مطلوب.")]
    [StringLength(300, ErrorMessage = "العنوان أطول من الحد المسموح.")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "الوصف مطلوب.")]
    [StringLength(2000, MinimumLength = 20, ErrorMessage = "الوصف يجب أن يكون بين ٢٠ و ٢٠٠٠ حرف.")]
    public string DescriptionAr { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "رقم الهاتف أطول من الحد المسموح.")]
    public string? PhoneNumber { get; set; }

    [EmailAddress(ErrorMessage = "صيغة بريد التواصل غير صحيحة.")]
    [StringLength(200, ErrorMessage = "بريد التواصل أطول من الحد المسموح.")]
    public string? ContactEmail { get; set; }

    [StringLength(200, ErrorMessage = "الموقع الإلكتروني أطول من الحد المسموح.")]
    public string? Website { get; set; }

    /// <summary>Specialties the facility declares; at least one is required.</summary>
    [MinLength(1, ErrorMessage = "اختر تخصصاً واحداً على الأقل.")]
    public int[] SpecialtyIds { get; set; } = Array.Empty<int>();
}

public class LoginRequest
{
    [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور مطلوبة.")]
    public string Password { get; set; } = string.Empty;
}

public record ProviderFacilityDto(
    int Id,
    string NameAr,
    string FacilityTypeNameAr,
    string GovernorateNameAr,
    string CityArea,
    string Address,
    string ApprovalStatus,
    bool IsActive,
    int EquipmentCount,
    int TrainingCount,
    bool IsDemoData = false
);

public record ProviderMeDto(
    int UserId,
    string FullName,
    string Email,
    string Role,
    ProviderFacilityDto? Facility,
    bool HasPassword
);

public class ProviderFacilityUpdateRequest
{
    [Required(ErrorMessage = "اسم المنشأة مطلوب.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "اسم المنشأة يجب أن يكون بين ٣ و ٢٠٠ حرف.")]
    public string NameAr { get; set; } = string.Empty;

    [Required(ErrorMessage = "الوصف مطلوب.")]
    [StringLength(2000, MinimumLength = 20, ErrorMessage = "الوصف يجب أن يكون بين ٢٠ و ٢٠٠٠ حرف.")]
    public string DescriptionAr { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "المحافظة مطلوبة.")]
    public int GovernorateId { get; set; }

    [Required(ErrorMessage = "المدينة أو المنطقة مطلوبة.")]
    [StringLength(120, ErrorMessage = "المدينة أو المنطقة أطول من الحد المسموح.")]
    public string CityArea { get; set; } = string.Empty;

    [Required(ErrorMessage = "العنوان مطلوب.")]
    [StringLength(300, ErrorMessage = "العنوان أطول من الحد المسموح.")]
    public string Address { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "مواعيد العمل أطول من الحد المسموح.")]
    public string? WorkingHours { get; set; }

    [StringLength(1000, ErrorMessage = "سياسة الإشراف أطول من الحد المسموح.")]
    public string? SupervisionPolicyAr { get; set; }

    [StringLength(30, ErrorMessage = "رقم الهاتف أطول من الحد المسموح.")]
    public string? PhoneNumber { get; set; }

    [StringLength(30, ErrorMessage = "رقم واتساب أطول من الحد المسموح.")]
    public string? WhatsAppNumber { get; set; }

    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    [StringLength(200, ErrorMessage = "البريد الإلكتروني أطول من الحد المسموح.")]
    public string? Email { get; set; }

    [StringLength(200, ErrorMessage = "الموقع الإلكتروني أطول من الحد المسموح.")]
    public string? Website { get; set; }

    [MinLength(1, ErrorMessage = "اختر تخصصاً واحداً على الأقل.")]
    public int[] SpecialtyIds { get; set; } = Array.Empty<int>();

    /// <summary>Premium section, editable only while the facility is on an active Gold plan.</summary>
    [StringLength(1000, ErrorMessage = "القسم الإضافي أطول من الحد المسموح.")]
    public string? HighlightsAr { get; set; }
}

public class EquipmentUpsertRequest
{
    [Required(ErrorMessage = "اسم الجهاز مطلوب.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "اسم الجهاز يجب أن يكون بين ٣ و ٢٠٠ حرف.")]
    public string NameAr { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "الاسم الإنجليزي أطول من الحد المسموح.")]
    public string? NameEn { get; set; }

    [Required(ErrorMessage = "الوصف مطلوب.")]
    [StringLength(2000, MinimumLength = 20, ErrorMessage = "الوصف يجب أن يكون بين ٢٠ و ٢٠٠٠ حرف.")]
    public string DescriptionAr { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "فئة الجهاز مطلوبة.")]
    public int CategoryId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "التخصص مطلوب.")]
    public int SpecialtyId { get; set; }

    public bool IsAvailable { get; set; } = true;
    public bool IsSupervised { get; set; } = true;

    [StringLength(500, ErrorMessage = "معلومات الإشراف أطول من الحد المسموح.")]
    public string? SupervisionInfoAr { get; set; }

    [StringLength(500, ErrorMessage = "متطلبات الاستخدام أطول من الحد المسموح.")]
    public string? UsageRequirementsAr { get; set; }

    [StringLength(1000, ErrorMessage = "الإمكانيات أطول من الحد المسموح.")]
    public string? CapabilitiesText { get; set; }

    [StringLength(1000, ErrorMessage = "التطبيقات أطول من الحد المسموح.")]
    public string? ApplicationsText { get; set; }
}

public class TrainingUpsertRequest
{
    [Required(ErrorMessage = "عنوان التدريب مطلوب.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "العنوان يجب أن يكون بين ٣ و ٢٠٠ حرف.")]
    public string TitleAr { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "العنوان الإنجليزي أطول من الحد المسموح.")]
    public string? TitleEn { get; set; }

    [Required(ErrorMessage = "الوصف مطلوب.")]
    [StringLength(2000, MinimumLength = 20, ErrorMessage = "الوصف يجب أن يكون بين ٢٠ و ٢٠٠٠ حرف.")]
    public string DescriptionAr { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "التخصص مطلوب.")]
    public int SpecialtyId { get; set; }

    [StringLength(1000, ErrorMessage = "الأهداف التعليمية أطول من الحد المسموح.")]
    public string? LearningObjectivesText { get; set; }

    [StringLength(500, ErrorMessage = "تفاصيل الإشراف أطول من الحد المسموح.")]
    public string? SupervisionDetailsAr { get; set; }

    [StringLength(500, ErrorMessage = "المتطلبات أطول من الحد المسموح.")]
    public string? RequirementsAr { get; set; }

    [StringLength(100, ErrorMessage = "المدة أطول من الحد المسموح.")]
    public string? DurationAr { get; set; }

    [StringLength(200, ErrorMessage = "الجدول أطول من الحد المسموح.")]
    public string? ScheduleAr { get; set; }

    [StringLength(100, ErrorMessage = "طريقة الحضور أطول من الحد المسموح.")]
    public string? AttendanceModeAr { get; set; }

    [StringLength(300, ErrorMessage = "معلومات الشهادة أطول من الحد المسموح.")]
    public string? CertificateInfoAr { get; set; }

    public bool IsAvailable { get; set; } = true;
    public bool IsSupervised { get; set; } = true;
    /// <summary>The course price in Egyptian pounds: required, never negative, never free by accident.</summary>
    [Required(ErrorMessage = "سعر الدورة مطلوب.")]
    [Range(typeof(decimal), "1", "1000000", ErrorMessage = "السعر يجب أن يكون بين ١ و ١٠٠٠٠٠٠ جنيه.")]
    public decimal? PriceEgp { get; set; }
}

public record ProviderFacilityDetailDto(
    int Id,
    string NameAr,
    string DescriptionAr,
    int FacilityTypeId,
    string FacilityTypeNameAr,
    int GovernorateId,
    string GovernorateNameAr,
    string CityArea,
    string Address,
    string? WorkingHours,
    string? SupervisionPolicyAr,
    string ApprovalStatus,
    bool IsActive,
    ProviderContactDto? Contact,
    IReadOnlyList<ProviderSpecialtyDto> Specialties,
    IReadOnlyList<ProviderImageDto> Images,
    int EquipmentCount,
    int TrainingCount,
    bool IsGold = false,
    string? HighlightsAr = null,
    bool IsDemoData = false
);

/// <summary>An uploaded image as the portal sees it: enough to show a thumbnail and delete it.</summary>
public record ProviderImageDto(int Id, string ImageUrl, string? AltText, bool IsCover, int SortOrder);

public record ProviderContactDto(string? PhoneNumber, string? WhatsAppNumber, string? Email, string? Website);

public record ProviderSpecialtyDto(int Id, string NameAr);
