using System.ComponentModel.DataAnnotations;

namespace PractiMed.Api.DTOs;

/// <summary>
/// Closing an account on purpose. The current password proves it is the owner asking, and the typed
/// word proves it was meant; one stray click cannot delete an account.
/// </summary>
public class DeleteAccountRequest
{
    [Required(ErrorMessage = "كلمة المرور مطلوبة.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "اكتب كلمة «حذف» في خانة التأكيد.")]
    public string ConfirmText { get; set; } = string.Empty;
}
