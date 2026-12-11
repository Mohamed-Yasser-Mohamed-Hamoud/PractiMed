using System.ComponentModel.DataAnnotations;

namespace PractiMed.Api.DTOs;

/// <summary>What a registration answers with: no session yet, the address the code went to.</summary>
public record PendingAccountDto(int UserId, string FullName, string Email, bool EmailSent);

/// <summary>The code the person typed, and the address it was sent to.</summary>
public class VerifyEmailCodeRequest
{
    [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "الكود مطلوب.")]
    [StringLength(10, MinimumLength = 6, ErrorMessage = "الكود ٦ أرقام.")]
    public string Code { get; set; } = string.Empty;
}

/// <summary>Asking for a fresh code on the same address.</summary>
public class ResendEmailCodeRequest
{
    [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    public string Email { get; set; } = string.Empty;
}
