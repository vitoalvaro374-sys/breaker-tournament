using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using BreakerTournament.Models;

namespace BreakerTournament.ViewModels;

public class TeamRegistrationViewModel
{
    [Required(ErrorMessage = "Teamname ist erforderlich.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Teamname muss zwischen 3 und 100 Zeichen lang sein.")]
    [Display(Name = "Teamname")]
    public string TeamName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Teamkürzel ist erforderlich.")]
    [StringLength(10, MinimumLength = 2, ErrorMessage = "Teamkürzel muss zwischen 2 und 10 Zeichen lang sein.")]
    [RegularExpression(@"^[A-Za-z0-9]+$", ErrorMessage = "Teamkürzel darf nur Buchstaben und Zahlen enthalten.")]
    [Display(Name = "Teamkürzel")]
    public string Tag { get; set; } = string.Empty;

    [Required(ErrorMessage = "Beschreibung ist erforderlich.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Beschreibung muss zwischen 10 und 1000 Zeichen lang sein.")]
    [Display(Name = "Beschreibung")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Name des Captains ist erforderlich.")]
    [StringLength(100, ErrorMessage = "Name des Captains darf maximal 100 Zeichen lang sein.")]
    [Display(Name = "Name des Captains")]
    public string CaptainName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-Mail-Adresse ist erforderlich.")]
    [EmailAddress(ErrorMessage = "Bitte geben Sie eine gültige E-Mail-Adresse ein.")]
    [Display(Name = "E-Mail-Adresse")]
    public string CaptainEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Discord-Name ist erforderlich.")]
    [StringLength(100, ErrorMessage = "Discord-Name darf maximal 100 Zeichen lang sein.")]
    [Display(Name = "Discord-Name")]
    public string CaptainDiscord { get; set; } = string.Empty;

    [Display(Name = "Teamlogo (optional)")]
    public IFormFile? TeamLogo { get; set; }

    [Required(ErrorMessage = "Mindestens 5 Hauptspieler sind erforderlich.")]
    [MinLength(5, ErrorMessage = "Es müssen genau 5 Hauptspieler angegeben werden.")]
    [MaxLength(5, ErrorMessage = "Es dürfen maximal 5 Hauptspieler angegeben werden.")]
    public List<PlayerRegistrationViewModel> MainPlayers { get; set; } = new();

    [MaxLength(2, ErrorMessage = "Es dürfen maximal 2 Ersatzspieler angegeben werden.")]
    public List<PlayerRegistrationViewModel> SubstitutePlayers { get; set; } = new();

    [Required(ErrorMessage = "Sie müssen den Turnierregeln zustimmen.")]
    [Range(typeof(bool), "true", "true", ErrorMessage = "Sie müssen den Turnierregeln zustimmen.")]
    [Display(Name = "Ich stimme den Turnierregeln zu")]
    public bool AcceptRules { get; set; }

    [Required(ErrorMessage = "Sie müssen der Datenschutzerklärung zustimmen.")]
    [Range(typeof(bool), "true", "true", ErrorMessage = "Sie müssen der Datenschutzerklärung zustimmen.")]
    [Display(Name = "Ich stimme der Datenschutzerklärung zu")]
    public bool AcceptPrivacy { get; set; }
}

public class PlayerRegistrationViewModel
{
    [Required(ErrorMessage = "Anzeigename ist erforderlich.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Anzeigename muss zwischen 2 und 50 Zeichen lang sein.")]
    [Display(Name = "Anzeigename")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Riot-ID ist erforderlich.")]
    [StringLength(100, ErrorMessage = "Riot-ID darf maximal 100 Zeichen lang sein.")]
    [RegularExpression(@"^.+#.+$", ErrorMessage = "Riot-ID muss im Format 'Name#Tag' sein (z.B. Spieler#EUW1).")]
    [Display(Name = "Riot-ID")]
    public string RiotId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Position ist erforderlich.")]
    [Display(Name = "Position")]
    public PlayerPosition Position { get; set; }

    public bool IsSubstitute { get; set; }
}
