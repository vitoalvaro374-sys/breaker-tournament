using System.ComponentModel.DataAnnotations;
using BreakerTournament.Models;

namespace BreakerTournament.ViewModels;

public class TournamentSettingsViewModel : IValidatableObject
{
    public int Id { get; set; }
    
    [Required(ErrorMessage = "Name ist erforderlich")]
    [StringLength(200)]
    [Display(Name = "Turniername")]
    public string Name { get; set; } = string.Empty;
    
    [StringLength(2000)]
    [Display(Name = "Beschreibung")]
    public string? Description { get; set; }
    
    [Display(Name = "Startdatum")]
    public DateTime StartDate { get; set; }
    
    [Display(Name = "Enddatum")]
    public DateTime EndDate { get; set; }
    
    [Range(2, 32, ErrorMessage = "Maximale Teamanzahl muss zwischen 2 und 32 liegen")]
    [Display(Name = "Maximale Anzahl Teams")]
    public int MaxTeams { get; set; }
    
    [Display(Name = "Anmeldung geöffnet")]
    public bool RegistrationOpen { get; set; }
    
    [Display(Name = "Turnierstatus")]
    public TournamentStatus Status { get; set; }
    
    // Check-In Settings
    [Range(5, 180, ErrorMessage = "Check-In muss zwischen 5 und 180 Minuten vor dem Match öffnen")]
    [Display(Name = "Check-In öffnet (Minuten vor Match)")]
    public int CheckInOpenMinutesBeforeMatch { get; set; } = 30;
    
    [Range(0, 60, ErrorMessage = "Check-In muss zwischen 0 und 60 Minuten nach Matchbeginn schließen")]
    [Display(Name = "Check-In schließt (Minuten nach Matchbeginn)")]
    public int CheckInCloseMinutesAfterMatchStart { get; set; } = 5;
    
    [Range(1, 120, ErrorMessage = "Erinnerung muss zwischen 1 und 120 Minuten vor dem Match sein")]
    [Display(Name = "Erinnerung (Minuten vor Match)")]
    public int CheckInReminderMinutesBeforeMatch { get; set; } = 10;
    
    // Notification Settings
    [Display(Name = "E-Mail-Benachrichtigungen aktiviert")]
    public bool EmailNotificationsEnabled { get; set; } = false;
    
    [Display(Name = "Discord-Benachrichtigungen aktiviert")]
    public bool DiscordNotificationsEnabled { get; set; } = false;
    
    [Display(Name = "Automatische Check-In-Token")]
    public bool AutomaticCheckInTokensEnabled { get; set; } = true;
    
    // Tournament Format
    [Display(Name = "Turnierformat")]
    public TournamentFormat CurrentFormat { get; set; } = TournamentFormat.SingleElimination;
    
    [Display(Name = "Neues Turnierformat")]
    public TournamentFormat? NewFormat { get; set; }
    
    public List<TournamentFormatOption> AvailableFormats { get; set; } = new();
    
    public List<TournamentPhaseInfo> TournamentPhases { get; set; } = new();
    
    public bool CanChangeFormat { get; set; }
    
    public string? FormatChangeBlockedReason { get; set; }
    
    // For validation warnings
    public bool IsEmailConfigured { get; set; }
    public bool IsDiscordConfigured { get; set; }
    
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Erinnerung darf nicht vor Check-In-Öffnung liegen
        if (CheckInReminderMinutesBeforeMatch > CheckInOpenMinutesBeforeMatch)
        {
            yield return new ValidationResult(
                "Die Erinnerung darf nicht vor der Check-In-Öffnung liegen.",
                new[] { nameof(CheckInReminderMinutesBeforeMatch) });
        }
        
        // Negative Werte prüfen (zusätzlich zu Range-Attributen)
        if (CheckInOpenMinutesBeforeMatch < 0)
        {
            yield return new ValidationResult(
                "Negative Werte sind nicht zulässig.",
                new[] { nameof(CheckInOpenMinutesBeforeMatch) });
        }
        
        if (CheckInCloseMinutesAfterMatchStart < 0)
        {
            yield return new ValidationResult(
                "Negative Werte sind nicht zulässig.",
                new[] { nameof(CheckInCloseMinutesAfterMatchStart) });
        }
        
        if (CheckInReminderMinutesBeforeMatch < 0)
        {
            yield return new ValidationResult(
                "Negative Werte sind nicht zulässig.",
                new[] { nameof(CheckInReminderMinutesBeforeMatch) });
        }
        
        // Warnung bei aktivierten Benachrichtigungen ohne Konfiguration
        if (EmailNotificationsEnabled && !IsEmailConfigured)
        {
            yield return new ValidationResult(
                "Warnung: E-Mail-Benachrichtigungen sind aktiviert, aber E-Mail ist nicht konfiguriert.",
                new[] { nameof(EmailNotificationsEnabled) });
        }
        
        if (DiscordNotificationsEnabled && !IsDiscordConfigured)
        {
            yield return new ValidationResult(
                "Warnung: Discord-Benachrichtigungen sind aktiviert, aber Discord ist nicht konfiguriert.",
                new[] { nameof(DiscordNotificationsEnabled) });
        }
    }
}

public class TournamentFormatOption
{
    public TournamentFormat Format { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public bool IsCurrent { get; set; }
}

public class TournamentPhaseInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string PhaseType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int Order { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
}
