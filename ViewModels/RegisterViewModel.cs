using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.ViewModels;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Benutzername ist erforderlich.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Benutzername muss zwischen 3 und 50 Zeichen lang sein.")]
    [Display(Name = "Benutzername")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-Mail ist erforderlich.")]
    [EmailAddress(ErrorMessage = "Ungültige E-Mail-Adresse.")]
    [Display(Name = "E-Mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Passwort ist erforderlich.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Passwort muss mindestens 8 Zeichen lang sein.")]
    [DataType(DataType.Password)]
    [Display(Name = "Passwort")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Passwort-Bestätigung ist erforderlich.")]
    [DataType(DataType.Password)]
    [Display(Name = "Passwort bestätigen")]
    [Compare("Password", ErrorMessage = "Passwörter stimmen nicht überein.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Display(Name = "Ich akzeptiere die Datenschutzerklärung und Nutzungsbedingungen")]
    [Range(typeof(bool), "true", "true", ErrorMessage = "Sie müssen die Datenschutzerklärung und Nutzungsbedingungen akzeptieren.")]
    public bool AcceptTerms { get; set; }

    // reCAPTCHA token (wird vom Frontend gesetzt)
    public string? RecaptchaToken { get; set; }
}
