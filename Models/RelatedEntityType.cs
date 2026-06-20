namespace BreakerTournament.Models;

/// <summary>
/// Typ der zugehörigen Entität.
/// </summary>
public enum RelatedEntityType
{
    /// <summary>Keine zugehörige Entität</summary>
    None,
    
    /// <summary>Team</summary>
    Team,
    
    /// <summary>Match</summary>
    Match,
    
    /// <summary>Turnier</summary>
    Tournament,
    
    /// <summary>Check-in</summary>
    CheckIn,
    
    /// <summary>Benutzer</summary>
    User
}
