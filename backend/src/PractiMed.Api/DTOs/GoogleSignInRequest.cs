using System.ComponentModel.DataAnnotations;

namespace PractiMed.Api.DTOs;

/// <summary>The ID token the Google button hands to the page, verified on the server.</summary>
public class GoogleSignInRequest
{
    [Required(ErrorMessage = "رمز جوجل مطلوب.")]
    public string IdToken { get; set; } = string.Empty;
}
