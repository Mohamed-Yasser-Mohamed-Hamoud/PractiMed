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
    int TrainingCount
);

public record ProviderMeDto(
    int UserId,
    string FullName,
    string Email,
    string Role,
    ProviderFacilityDto? Facility
);
