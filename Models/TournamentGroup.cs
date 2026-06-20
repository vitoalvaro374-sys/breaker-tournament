using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

/// <summary>
/// Repräsentiert eine Gruppe innerhalb einer Gruppenphase
/// </summary>
public class TournamentGroup
{
    public int Id { get; set; }
    
    [Required]
    public int TournamentId { get; set; }
    
    public Tournament Tournament { get; set; } = null!;
    
    public int? TournamentPhaseId { get; set; }
    
    public TournamentPhase? TournamentPhase { get; set; }
    
    [Required(ErrorMessage = "Gruppenname ist erforderlich")]
    [StringLength(100, ErrorMessage = "Gruppenname darf maximal 100 Zeichen lang sein")]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    [Range(1, 100, ErrorMessage = "DisplayOrder muss zwischen 1 und 100 liegen")]
    public int DisplayOrder { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? UpdatedAt { get; set; }
    
    // Navigation Properties
    public ICollection<GroupTeam> GroupTeams { get; set; } = new List<GroupTeam>();
    
    public ICollection<Match> Matches { get; set; } = new List<Match>();
}
