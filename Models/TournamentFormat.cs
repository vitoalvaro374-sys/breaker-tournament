using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

public enum TournamentFormat
{
    [Display(Name = "Single Elimination")]
    SingleElimination = 0,
    
    [Display(Name = "Double Elimination")]
    DoubleElimination = 1,
    
    [Display(Name = "Gruppenphase")]
    GroupStage = 2,
    
    [Display(Name = "Gruppenphase + Single Elimination")]
    GroupStageWithSingleElimination = 3,
    
    [Display(Name = "Gruppenphase + Double Elimination")]
    GroupStageWithDoubleElimination = 4
}
