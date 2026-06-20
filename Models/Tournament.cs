using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

public class Tournament
{
    public int Id { get; set; }
    
    [Required(ErrorMessage = "Name ist erforderlich")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
    
    [StringLength(2000)]
    public string? Description { get; set; }
    
    public DateTime StartDate { get; set; }
    
    public DateTime EndDate { get; set; }
    
    public int MaxTeams { get; set; }
    
    public bool RegistrationOpen { get; set; }
    
    public TournamentStatus Status { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    
    // Check-In Settings
    [Range(5, 180, ErrorMessage = "Check-In muss zwischen 5 und 180 Minuten vor dem Match öffnen")]
    public int CheckInOpenMinutesBeforeMatch { get; set; } = 30;
    
    [Range(0, 60, ErrorMessage = "Check-In muss zwischen 0 und 60 Minuten nach Matchbeginn schließen")]
    public int CheckInCloseMinutesAfterMatchStart { get; set; } = 5;
    
    [Range(1, 120, ErrorMessage = "Erinnerung muss zwischen 1 und 120 Minuten vor dem Match sein")]
    public int CheckInReminderMinutesBeforeMatch { get; set; } = 10;
    
    // Notification Settings
    public bool EmailNotificationsEnabled { get; set; } = false;
    
    public bool DiscordNotificationsEnabled { get; set; } = false;
    
    public bool AutomaticCheckInTokensEnabled { get; set; } = true;
    
    // Tournament Format
    public TournamentFormat Format { get; set; } = TournamentFormat.SingleElimination;
    
    public ICollection<Match> Matches { get; set; } = new List<Match>();
    
    public ICollection<TournamentPhase> Phases { get; set; } = new List<TournamentPhase>();
}

public enum TournamentStatus
{
    Upcoming,
    Registration,
    InProgress,
    Completed
}
