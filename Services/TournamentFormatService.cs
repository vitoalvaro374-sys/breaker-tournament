using BreakerTournament.Data;
using BreakerTournament.Models;
using Microsoft.EntityFrameworkCore;

namespace BreakerTournament.Services;

/// <summary>
/// Service zur Verwaltung verschiedener Turnierformat-Strategien
/// </summary>
public class TournamentFormatService : ITournamentFormatService
{
    private readonly ApplicationDbContext _context;
    private readonly IEnumerable<ITournamentFormatStrategy> _strategies;
    private readonly ILogger<TournamentFormatService> _logger;

    public TournamentFormatService(
        ApplicationDbContext context,
        IEnumerable<ITournamentFormatStrategy> strategies,
        ILogger<TournamentFormatService> logger)
    {
        _context = context;
        _strategies = strategies;
        _logger = logger;
    }

    /// <summary>
    /// Gibt die passende Strategie für ein Turnier zurück
    /// </summary>
    public ITournamentFormatStrategy? GetStrategyForTournament(TournamentFormat format)
    {
        return _strategies.FirstOrDefault(s => s.SupportedFormat == format);
    }

    /// <summary>
    /// Validiert die Konfiguration für ein Turnier
    /// </summary>
    public async Task<(bool IsValid, string? ErrorMessage)> ValidateConfigurationAsync(int tournamentId)
    {
        var tournament = await _context.Tournaments.FindAsync(tournamentId);
        
        if (tournament == null)
            return (false, "Turnier nicht gefunden.");

        var strategy = GetStrategyForTournament(tournament.Format);
        
        if (strategy == null)
        {
            _logger.LogWarning("Keine Strategie für Format {Format} verfügbar", tournament.Format);
            return (false, "Dieses Turnierformat ist derzeit noch nicht vollständig verfügbar.");
        }

        return await strategy.ValidateConfigurationAsync(tournamentId);
    }

    /// <summary>
    /// Generiert Matches für ein Turnier basierend auf seinem Format
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage, List<Match>? Matches)> GenerateMatchesAsync(int tournamentId)
    {
        var tournament = await _context.Tournaments.FindAsync(tournamentId);
        
        if (tournament == null)
            return (false, "Turnier nicht gefunden.", null);

        var strategy = GetStrategyForTournament(tournament.Format);
        
        if (strategy == null)
        {
            _logger.LogWarning("Keine Strategie für Format {Format} verfügbar", tournament.Format);
            return (false, "Dieses Turnierformat ist derzeit noch nicht vollständig verfügbar.", null);
        }

        // Validiere zuerst
        var (isValid, errorMessage) = await strategy.ValidateConfigurationAsync(tournamentId);
        
        if (!isValid)
            return (false, errorMessage, null);

        try
        {
            var matches = await strategy.GenerateMatchesAsync(tournamentId);
            _logger.LogInformation("Erfolgreich {Count} Matches für Turnier {TournamentId} generiert", matches.Count, tournamentId);
            return (true, null, matches);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Generieren von Matches für Turnier {TournamentId}", tournamentId);
            return (false, $"Fehler beim Generieren der Matches: {ex.Message}", null);
        }
    }

    /// <summary>
    /// Behandelt das Abschließen eines Matches
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage)> HandleMatchCompletedAsync(int matchId, int winnerTeamId)
    {
        var match = await _context.Matches
            .Include(m => m.Tournament)
            .FirstOrDefaultAsync(m => m.Id == matchId);

        if (match == null)
            return (false, "Match nicht gefunden.");

        var strategy = GetStrategyForTournament(match.Tournament.Format);
        
        if (strategy == null)
        {
            _logger.LogWarning("Keine Strategie für Format {Format} verfügbar", match.Tournament.Format);
            return (false, "Dieses Turnierformat ist derzeit noch nicht vollständig verfügbar.");
        }

        try
        {
            await strategy.HandleMatchCompletedAsync(matchId, winnerTeamId);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Behandeln des abgeschlossenen Matches {MatchId}", matchId);
            return (false, $"Fehler beim Verarbeiten des Match-Ergebnisses: {ex.Message}");
        }
    }

    /// <summary>
    /// Gibt alle verfügbaren Formate zurück
    /// </summary>
    public IEnumerable<TournamentFormat> GetAvailableFormats()
    {
        return _strategies.Select(s => s.SupportedFormat);
    }

    /// <summary>
    /// Prüft, ob ein Format unterstützt wird
    /// </summary>
    public bool IsFormatSupported(TournamentFormat format)
    {
        return _strategies.Any(s => s.SupportedFormat == format);
    }
}
