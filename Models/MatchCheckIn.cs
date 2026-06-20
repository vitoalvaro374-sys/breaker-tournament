using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

public class MatchCheckIn
{
    public int Id { get; set; }
    
    public int MatchId { get; set; }
    
    public Match Match { get; set; } = null!;
    
    public int TeamId { get; set; }
    
    public Team Team { get; set; } = null!;
    
    public DateTime? CheckedInAt { get; set; }
    
    [StringLength(100)]
    public string? CheckedInBy { get; set; }
    
    public MatchCheckInStatus Status { get; set; } = MatchCheckInStatus.NotCheckedIn;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public enum MatchCheckInStatus
{
    NotCheckedIn,       // Nicht eingecheckt
    CheckedIn,          // Eingecheckt
    Late,               // Verspätet eingecheckt
    Cancelled,          // Abgebrochen
    ManuallyConfirmed   // Manuell bestätigt
}
