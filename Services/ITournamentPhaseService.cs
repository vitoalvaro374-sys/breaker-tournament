using BreakerTournament.Models;

namespace BreakerTournament.Services;

public interface ITournamentPhaseService
{
    /// <summary>
    /// Erstellt idempotent alle Phasen für ein Turnier basierend auf seinem Format.
    /// </summary>
    Task EnsurePhasesForTournamentAsync(int tournamentId);
    
    /// <summary>
    /// Versucht bestehende Matches einer Phase zuzuordnen.
    /// </summary>
    Task AssignExistingMatchesToPhasesAsync(int tournamentId);
    
    /// <summary>
    /// Gibt die Phase für einen bestimmten PhaseType zurück.
    /// </summary>
    Task<TournamentPhase?> GetPhaseAsync(int tournamentId, TournamentPhaseType phaseType);
}
