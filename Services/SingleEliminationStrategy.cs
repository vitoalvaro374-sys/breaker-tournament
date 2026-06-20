using BreakerTournament.Data;
using BreakerTournament.Models;
using Microsoft.EntityFrameworkCore;

namespace BreakerTournament.Services;

/// <summary>
/// Strategie für Single Elimination Turniere
/// </summary>
public class SingleEliminationStrategy : ITournamentFormatStrategy
{
    private readonly ApplicationDbContext _context;
    private readonly ITournamentBracketService _bracketService;
    private readonly ILogger<SingleEliminationStrategy> _logger;

    public SingleEliminationStrategy(
        ApplicationDbContext context,
        ITournamentBracketService bracketService,
        ILogger<SingleEliminationStrategy> logger)
    {
        _context = context;
        _bracketService = bracketService;
        _logger = logger;
    }

    public TournamentFormat SupportedFormat => TournamentFormat.SingleElimination;

    public async Task<(bool IsValid, string? ErrorMessage)> ValidateConfigurationAsync(int tournamentId)
    {
        var tournament = await _context.Tournaments
            .Include(t => t.Matches)
            .FirstOrDefaultAsync(t => t.Id == tournamentId);

        if (tournament == null)
            return (false, "Turnier nicht gefunden.");

        // Prüfe, ob bereits Matches existieren
        if (tournament.Matches.Any())
            return (false, "Turnier hat bereits Matches. Löschen Sie diese zuerst.");

        // Zähle bestätigte Teams
        var approvedTeamsCount = await _context.Teams
            .CountAsync(t => t.Status == RegistrationStatus.Approved);

        if (approvedTeamsCount < 2)
            return (false, "Mindestens 2 bestätigte Teams erforderlich.");

        if (approvedTeamsCount > 64)
            return (false, "Maximal 64 Teams werden unterstützt.");

        return (true, null);
    }

    public async Task<List<Match>> GenerateMatchesAsync(int tournamentId)
    {
        _logger.LogInformation("Generiere Single Elimination Bracket für Turnier {TournamentId}", tournamentId);
        
        // Delegiere an den bestehenden TournamentBracketService
        return await _bracketService.GenerateSingleEliminationBracketAsync(tournamentId, randomSeed: false);
    }

    public async Task HandleMatchCompletedAsync(int matchId, int winnerTeamId)
    {
        _logger.LogInformation("Behandle abgeschlossenes Match {MatchId} mit Gewinner {WinnerTeamId}", matchId, winnerTeamId);
        
        // Delegiere an den bestehenden TournamentBracketService für Gewinner-Weiterleitung
        await _bracketService.UpdateMatchWinnerAsync(matchId, winnerTeamId);
    }
}
