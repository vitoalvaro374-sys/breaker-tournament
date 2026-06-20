using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

public enum TournamentPhaseStatus
{
    [Display(Name = "Geplant")]
    Planned = 0,
    
    [Display(Name = "Aktiv")]
    Active = 1,
    
    [Display(Name = "Abgeschlossen")]
    Completed = 2,
    
    [Display(Name = "Abgesagt")]
    Cancelled = 3
}
