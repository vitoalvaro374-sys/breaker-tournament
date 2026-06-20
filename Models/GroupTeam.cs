using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

/// <summary>
/// Zuordnung von Teams zu Turniergruppen
/// </summary>
public class GroupTeam
{
    public int Id { get; set; }
    
    [Required]
    public int TournamentGroupId { get; set; }
    
    public TournamentGroup TournamentGroup { get; set; } = null!;
    
    [Required]
    public int TeamId { get; set; }
    
    public Team Team { get; set; } = null!;
    
    /// <summary>
    /// Optionale Seed-Position des Teams innerhalb der Gruppe
    /// </summary>
    [Range(1, 32, ErrorMessage = "Seed muss zwischen 1 und 32 liegen")]
    public int? Seed { get; set; }
    
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}
