using BreakerTournament.Models;

namespace BreakerTournament.Services;

/// <summary>
/// Strategie-Interface für verschiedene Turnierformate
/// </summary>
public interface ITournamentFormatStrategy
{
    /// <summary>
    /// Das unterstützte Turnierformat
    /// </summary>
    TournamentFormat SupportedFormat { get; }
    
    /// <summary>
    /// Validiert die Turnierkonfiguration für dieses Format
    /// </summary>
    Task<(bool IsValid, string? ErrorMessage)> ValidateConfigurationAsync(int tournamentId);
    
    /// <summary>
    /// Generiert alle Matches für das Turnier
    /// </summary>
    Task<List<Match>> GenerateMatchesAsync(int tournamentId);
    
    /// <summary>
    /// Wird aufgerufen, wenn ein Match abgeschlossen wurde, um Folgeaktionen durchzuführen
    /// </summary>
    Task HandleMatchCompletedAsync(int matchId, int winnerTeamId);
}
