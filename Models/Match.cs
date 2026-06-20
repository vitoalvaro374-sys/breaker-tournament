using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

public class Match
{
    public int Id { get; set; }
    
    public int TournamentId { get; set; }
    
    public Tournament Tournament { get; set; } = null!;
    
    public int? TournamentPhaseId { get; set; }
    
    public TournamentPhase? TournamentPhase { get; set; }
    
    public int? TournamentGroupId { get; set; }
    
    public TournamentGroup? TournamentGroup { get; set; }
    
    [Required(ErrorMessage = "Runde ist erforderlich")]
    [StringLength(100)]
    public string Round { get; set; } = string.Empty;
    
    public int? Team1Id { get; set; }
    
    public Team? Team1 { get; set; }
    
    public int? Team2Id { get; set; }
    
    public Team? Team2 { get; set; }
    
    public DateTime? ScheduledTime { get; set; }
    
    public int BestOf { get; set; } = 1;
    
    public int Team1Score { get; set; }
    
    public int Team2Score { get; set; }
    
    public int? WinnerTeamId { get; set; }
    
    public MatchStatus Status { get; set; } = MatchStatus.Scheduled;
    
    public string? StreamLink { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public enum MatchStatus
{
    Scheduled,      // Geplant
    InProgress,     // Läuft
    Completed,      // Beendet
    Postponed,      // Verschoben
    Cancelled       // Abgesagt
}
