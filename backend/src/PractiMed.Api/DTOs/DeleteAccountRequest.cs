using System.ComponentModel.DataAnnotations;

namespace PractiMed.Api.DTOs;

/// <summary>
/// Closing an account on purpose, with the lock that fits how it was created: a password account has
/// to give its current password back, a Google account has no password to give and proves the mailbox
/// with a code instead. The typed words stay on top, so one stray click cannot delete anything.
/// </summary>
public class DeleteAccountRequest
{
    [Required(ErrorMessage = "اكتب كلمة «حذف» في خانة التأكيد.")]
    public string ConfirmText { get; set; } = string.Empty;

    /// <summary>The current password, for an account that signs in with one.</summary>
    public string? CurrentPassword { get; set; }

    /// <summary>The code emailed to the account, for an account that signs in with Google.</summary>
    public string? Code { get; set; }
}

/// <summary>Asking for a code because the password is forgotten.</summary>
public class ForgotPasswordRequest
{
    [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    public string Email { get; set; } = string.Empty;
}

/// <summary>Choosing a new password with the code that was emailed.</summary>
public class ResetPasswordRequest
{
    [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "الكود مطلوب.")]
    [StringLength(10, MinimumLength = 6, ErrorMessage = "الكود ٦ أرقام.")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور الجديدة مطلوبة.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "كلمة المرور يجب أن تكون ٨ أحرف على الأقل.")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
