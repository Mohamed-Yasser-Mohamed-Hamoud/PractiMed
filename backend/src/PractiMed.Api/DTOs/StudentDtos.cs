using System.ComponentModel.DataAnnotations;

namespace PractiMed.Api.DTOs;

public class RegisterStudentRequest
{
    [Required(ErrorMessage = "الاسم مطلوب.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "الاسم يجب أن يكون بين ٣ و ١٥٠ حرفاً.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    [StringLength(200, ErrorMessage = "البريد الإلكتروني أطول من الحد المسموح.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "رقم الموبايل مطلوب.")]
    [StringLength(30, MinimumLength = 6, ErrorMessage = "رقم الموبايل غير صحيح.")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "الجامعة مطلوبة.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "اسم الجامعة يجب أن يكون بين ٢ و ١٥٠ حرفاً.")]
    public string University { get; set; } = string.Empty;

    [Range(1, 7, ErrorMessage = "السنة الدراسية يجب أن تكون بين ١ و ٧.")]
    public int AcademicYear { get; set; }

    [Required(ErrorMessage = "كلمة المرور مطلوبة.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "كلمة المرور يجب أن تكون ٨ أحرف على الأقل.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>
/// One comment as the API returns it. Author contact details are never part of it: a review shows
/// who wrote it and which facility they speak for, nothing more.
/// </summary>
public record ReviewDto(
    int Id,
    string TargetType,
    int TargetId,
    string TargetName,
    int AuthorUserId,
    string AuthorName,
    string AuthorRole,
    string? AuthorFacilityName,
    int? Rating,
    string Note,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    bool CanEdit,
    bool IsDemo = false
);

/// <summary>
/// The fields a student may change about themselves. The email is absent on purpose: it is the
/// sign-in identity, so it is shown on the page as read-only rather than edited here.
/// </summary>
public class UpdateStudentProfileRequest
{
    [Required(ErrorMessage = "الاسم مطلوب.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "الاسم يجب أن يكون بين ٣ و ١٥٠ حرفاً.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "رقم الموبايل مطلوب.")]
    [StringLength(30, MinimumLength = 6, ErrorMessage = "رقم الموبايل غير صحيح.")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "الجامعة مطلوبة.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "اسم الجامعة يجب أن يكون بين ٢ و ١٥٠ حرفاً.")]
    public string University { get; set; } = string.Empty;

    [Range(1, 7, ErrorMessage = "السنة الدراسية يجب أن تكون بين ١ و ٧.")]
    public int AcademicYear { get; set; }
}

/// <summary>The signed-in student's own page: their details, the comments they received, the average.</summary>
public record StudentMeDto(
    int UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string University,
    int AcademicYear,
    double? AverageRating,
    int ReviewCount,
    IReadOnlyList<ReviewDto> Reviews,
    bool HasPassword
);

/// <summary>
/// A student as another signed-in account sees them. Deliberately without email or mobile:
/// those stay on the student's own page and are never part of a profile another account can read.
/// </summary>
public record StudentProfileDto(
    int UserId,
    string FullName,
    string University,
    int AcademicYear,
    double? AverageRating,
    int ReviewCount,
    IReadOnlyList<ReviewDto> Reviews
);

/// <summary>Comments on one profile, with the average of the scores it received.</summary>
public record ProfileReviewsDto(
    double? AverageRating,
    int ReviewCount,
    IReadOnlyList<ReviewDto> Reviews
);

/// <summary>Who is signed in, for the public pages that show a comment form only to a signed-in visitor.</summary>
public record SessionUserDto(int UserId, string FullName, string Role, string? FacilityName);

public record SessionMeDto(bool SignedIn, SessionUserDto? User);

public record StudentListItemDto(
    int UserId,
    string FullName,
    string University,
    int AcademicYear,
    double? AverageRating,
    int ReviewCount
);

public class CreateReviewRequest
{
    /// <summary>"Student" or "Facility".</summary>
    [Required(ErrorMessage = "نوع الملف مطلوب.")]
    public string TargetType { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "الملف المطلوب غير صحيح.")]
    public int TargetId { get; set; }

    [Range(1, 5, ErrorMessage = "التقييم يجب أن يكون من ١ إلى ٥.")]
    public int? Rating { get; set; }

    [Required(ErrorMessage = "التعليق مطلوب.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "التعليق يجب أن يكون بين ٢ و ١٠٠٠ حرف.")]
    public string Note { get; set; } = string.Empty;
}

public class UpdateReviewRequest
{
    [Range(1, 5, ErrorMessage = "التقييم يجب أن يكون من ١ إلى ٥.")]
    public int? Rating { get; set; }

    [Required(ErrorMessage = "التعليق مطلوب.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "التعليق يجب أن يكون بين ٢ و ١٠٠٠ حرف.")]
    public string Note { get; set; } = string.Empty;
}
