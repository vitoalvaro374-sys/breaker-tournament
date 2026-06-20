using BreakerTournament.Models;

namespace BreakerTournament.Services;

/// <summary>
/// Interface für den Turnierformat-Service
/// </summary>
public interface ITournamentFormatService
{
    /// <summary>
    /// Gibt die passende Strategie für ein Turnier zurück
    /// </summary>
    ITournamentFormatStrategy? GetStrategyForTournament(TournamentFormat format);

    /// <summary>
    /// Validiert die Konfiguration für ein Turnier
    /// </summary>
    Task<(bool IsValid, string? ErrorMessage)> ValidateConfigurationAsync(int tournamentId);

    /// <summary>
    /// Generiert Matches für ein Turnier basierend auf seinem Format
    /// </summary>
    Task<(bool Success, string? ErrorMessage, List<Match>? Matches)> GenerateMatchesAsync(int tournamentId);

    /// <summary>
    /// Behandelt den Abschluss eines Matches (z.B. Progression zum nächsten Match)
    /// </summary>
    Task<(bool Success, string? ErrorMessage)> HandleMatchCompletedAsync(int matchId, int winnerTeamId);

    /// <summary>
    /// Gibt alle verfügbaren Turnierformate zurück
    /// </summary>
    IEnumerable<TournamentFormat> GetAvailableFormats();

    /// <summary>
    /// Prüft ob ein Format unterstützt wird
    /// </summary>
    bool IsFormatSupported(TournamentFormat format);
}
