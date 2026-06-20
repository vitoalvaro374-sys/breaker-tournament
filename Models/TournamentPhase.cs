using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

public class TournamentPhase
{
    public int Id { get; set; }
    
    [Required]
    public int TournamentId { get; set; }
    
    public Tournament? Tournament { get; set; }
    
    [Required(ErrorMessage = "Name ist erforderlich")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    public TournamentPhaseType PhaseType { get; set; }
    
    [Required]
    public TournamentPhaseStatus Status { get; set; } = TournamentPhaseStatus.Planned;
    
    [Required]
    [Range(1, 100, ErrorMessage = "Reihenfolge muss zwischen 1 und 100 liegen")]
    public int Order { get; set; }
    
    public DateTime? StartsAt { get; set; }
    
    public DateTime? EndsAt { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? UpdatedAt { get; set; }
}
