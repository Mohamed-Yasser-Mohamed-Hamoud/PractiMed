using System.ComponentModel.DataAnnotations;

namespace PractiMed.Api.DTOs;

/// <summary>Changing a password from the account area: prove the old one, then set the new one.</summary>
public class ChangePasswordRequest
{
    [Required(ErrorMessage = "كلمة المرور الحالية مطلوبة.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور الجديدة مطلوبة.")]
    [MinLength(8, ErrorMessage = "كلمة المرور الجديدة يجب أن تكون 8 أحرف على الأقل.")]
    public string NewPassword { get; set; } = string.Empty;
}
