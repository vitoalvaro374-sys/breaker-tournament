using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "E-Mail ist erforderlich")]
    [EmailAddress(ErrorMessage = "Ungültige E-Mail-Adresse")]
    [Display(Name = "E-Mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Passwort ist erforderlich")]
    [DataType(DataType.Password)]
    [Display(Name = "Passwort")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Angemeldet bleiben")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
