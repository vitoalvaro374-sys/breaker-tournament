using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

public enum TournamentPhaseType
{
    [Display(Name = "Registrierung")]
    Registration = 0,
    
    [Display(Name = "Gruppenphase")]
    GroupStage = 1,
    
    [Display(Name = "K.O.-Runde")]
    KnockoutStage = 2,
    
    [Display(Name = "Winner Bracket")]
    WinnerBracket = 3,
    
    [Display(Name = "Loser Bracket")]
    LoserBracket = 4,
    
    [Display(Name = "Grand Final")]
    GrandFinal = 5,
    
    [Display(Name = "Abgeschlossen")]
    Completed = 6
}
