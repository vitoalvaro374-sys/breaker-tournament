using BreakerTournament.Models;

namespace BreakerTournament.Services;

public interface IMatchCheckInService
{
    /// <summary>
    /// Berechnet das Check-in-Zeitfenster für ein Match
    /// </summary>
    /// <param name="match">Das Match</param>
    /// <returns>Tuple mit StartZeit und EndZeit des Check-in-Fensters</returns>
    (DateTime? StartTime, DateTime? EndTime) GetCheckInWindow(Match match);
    
    /// <summary>
    /// Prüft, ob ein Team zu einem Match gehört
    /// </summary>
    Task<bool> IsTeamInMatchAsync(int matchId, int teamId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Prüft, ob ein Match einen Check-in erlaubt
    /// </summary>
    Task<(bool IsAllowed, string? ErrorMessage)> CanCheckInAsync(int matchId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Führt einen Check-in für ein Team durch
    /// </summary>
    Task<(bool Success, string? ErrorMessage, MatchCheckInStatus? Status)> CheckInTeamAsync(
        int matchId, 
        int teamId, 
        string? checkedInBy = null, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Prüft, ob bereits ein Check-in für Team und Match existiert
    /// </summary>
    Task<MatchCheckIn?> GetCheckInAsync(int matchId, int teamId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Berechnet den Bereitschaftsstatus eines Matches
    /// </summary>
    /// <returns>Tuple mit BothTeamsReady und Liste der CheckIns</returns>
    Task<(bool BothTeamsReady, List<MatchCheckIn> CheckIns)> GetMatchReadinessAsync(
        int matchId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Berechnet den vollständigen Bereitschaftsstatus eines Matches inkl. aller Details.
    /// Zentrale Methode für alle Bereitschaftsinformationen.
    /// </summary>
    Task<MatchReadinessInfo> GetMatchReadinessInfoAsync(
        Match match,
        CancellationToken cancellationToken = default);
}
