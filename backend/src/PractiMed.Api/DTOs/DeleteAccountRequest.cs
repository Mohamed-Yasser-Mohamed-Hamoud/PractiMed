using System.ComponentModel.DataAnnotations;

namespace PractiMed.Api.DTOs;

/// <summary>
/// Closing an account on purpose. The typed words are the lock: an account signed in with Google has
/// no password to ask for, so the confirmation is a phrase the person has to write out, and one stray
/// click still cannot delete an account.
/// </summary>
public class DeleteAccountRequest
{
    /// <summary>Kept for older clients; no longer checked, because a Google account has no password.</summary>
    public string? Password { get; set; }

    [Required(ErrorMessage = "اكتب كلمة «حذف» في خانة التأكيد.")]
    public string ConfirmText { get; set; } = string.Empty;
}
