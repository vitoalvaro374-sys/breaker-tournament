using BreakerTournament.Data;
using BreakerTournament.Models;
using Microsoft.EntityFrameworkCore;

namespace BreakerTournament.Services;

public class TournamentPhaseService : ITournamentPhaseService
{
    private readonly ApplicationDbContext _context;

    public TournamentPhaseService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task EnsurePhasesForTournamentAsync(int tournamentId)
    {
        var tournament = await _context.Tournaments
            .Include(t => t.Phases)
            .FirstOrDefaultAsync(t => t.Id == tournamentId);

        if (tournament == null)
            throw new InvalidOperationException($"Turnier mit ID {tournamentId} nicht gefunden.");

        var requiredPhases = GetRequiredPhases(tournament.Format);
        
        foreach (var (phaseType, order) in requiredPhases)
        {
            // Prüfen ob Phase bereits existiert (idempotent)
            var existingPhase = tournament.Phases.FirstOrDefault(p => p.PhaseType == phaseType);
            
            if (existingPhase == null)
            {
                var phase = new TournamentPhase
                {
                    TournamentId = tournamentId,
                    Name = GetPhaseName(phaseType),
                    PhaseType = phaseType,
                    Status = order == 1 ? TournamentPhaseStatus.Active : TournamentPhaseStatus.Planned,
                    Order = order,
                    CreatedAt = DateTime.UtcNow
                };
                
                _context.TournamentPhases.Add(phase);
            }
        }

        await _context.SaveChangesAsync();
    }

    public async Task AssignExistingMatchesToPhasesAsync(int tournamentId)
    {
        var tournament = await _context.Tournaments
            .Include(t => t.Phases)
            .Include(t => t.Matches)
            .FirstOrDefaultAsync(t => t.Id == tournamentId);

        if (tournament == null)
            return;

        // Matches ohne Phase finden
        var unmatchedMatches = tournament.Matches
            .Where(m => m.TournamentPhaseId == null)
            .ToList();

        if (!unmatchedMatches.Any())
            return;

        // Versuchen, Matches zuzuordnen basierend auf Format
        switch (tournament.Format)
        {
            case TournamentFormat.SingleElimination:
                var knockoutPhase = tournament.Phases
                    .FirstOrDefault(p => p.PhaseType == TournamentPhaseType.KnockoutStage);
                
                if (knockoutPhase != null)
                {
                    foreach (var match in unmatchedMatches)
                    {
                        match.TournamentPhaseId = knockoutPhase.Id;
                        match.TournamentPhase = knockoutPhase;
                    }
                }
                break;

            case TournamentFormat.DoubleElimination:
                // Versuchen anhand des Round-Strings zuzuordnen
                var winnerBracket = tournament.Phases
                    .FirstOrDefault(p => p.PhaseType == TournamentPhaseType.WinnerBracket);
                var loserBracket = tournament.Phases
                    .FirstOrDefault(p => p.PhaseType == TournamentPhaseType.LoserBracket);
                var grandFinal = tournament.Phases
                    .FirstOrDefault(p => p.PhaseType == TournamentPhaseType.GrandFinal);

                foreach (var match in unmatchedMatches)
                {
                    if (match.Round.Contains("Final", StringComparison.OrdinalIgnoreCase) && grandFinal != null)
                    {
                        match.TournamentPhaseId = grandFinal.Id;
                    }
                    else if (match.Round.Contains("Loser", StringComparison.OrdinalIgnoreCase) && loserBracket != null)
                    {
                        match.TournamentPhaseId = loserBracket.Id;
                    }
                    else if (winnerBracket != null)
                    {
                        match.TournamentPhaseId = winnerBracket.Id;
                    }
                }
                break;

            case TournamentFormat.GroupStage:
                var groupStage = tournament.Phases
                    .FirstOrDefault(p => p.PhaseType == TournamentPhaseType.GroupStage);
                
                if (groupStage != null)
                {
                    foreach (var match in unmatchedMatches)
                    {
                        match.TournamentPhaseId = groupStage.Id;
                    }
                }
                break;

            case TournamentFormat.GroupStageWithSingleElimination:
                var gsKnockout = tournament.Phases
                    .FirstOrDefault(p => p.PhaseType == TournamentPhaseType.KnockoutStage);
                var gsGroup = tournament.Phases
                    .FirstOrDefault(p => p.PhaseType == TournamentPhaseType.GroupStage);

                foreach (var match in unmatchedMatches)
                {
                    if (match.Round.Contains("Gruppe", StringComparison.OrdinalIgnoreCase) || 
                        match.Round.Contains("Group", StringComparison.OrdinalIgnoreCase))
                    {
                        if (gsGroup != null)
                            match.TournamentPhaseId = gsGroup.Id;
                    }
                    else if (gsKnockout != null)
                    {
                        match.TournamentPhaseId = gsKnockout.Id;
                    }
                }
                break;

            case TournamentFormat.GroupStageWithDoubleElimination:
                var gsdeWinner = tournament.Phases
                    .FirstOrDefault(p => p.PhaseType == TournamentPhaseType.WinnerBracket);
                var gsdeLoser = tournament.Phases
                    .FirstOrDefault(p => p.PhaseType == TournamentPhaseType.LoserBracket);
                var gsdeFinal = tournament.Phases
                    .FirstOrDefault(p => p.PhaseType == TournamentPhaseType.GrandFinal);
                var gsdeGroup = tournament.Phases
                    .FirstOrDefault(p => p.PhaseType == TournamentPhaseType.GroupStage);

                foreach (var match in unmatchedMatches)
                {
                    if (match.Round.Contains("Gruppe", StringComparison.OrdinalIgnoreCase) || 
                        match.Round.Contains("Group", StringComparison.OrdinalIgnoreCase))
                    {
                        if (gsdeGroup != null)
                            match.TournamentPhaseId = gsdeGroup.Id;
                    }
                    else if (match.Round.Contains("Final", StringComparison.OrdinalIgnoreCase) && gsdeFinal != null)
                    {
                        match.TournamentPhaseId = gsdeFinal.Id;
                    }
                    else if (match.Round.Contains("Loser", StringComparison.OrdinalIgnoreCase) && gsdeLoser != null)
                    {
                        match.TournamentPhaseId = gsdeLoser.Id;
                    }
                    else if (gsdeWinner != null)
                    {
                        match.TournamentPhaseId = gsdeWinner.Id;
                    }
                }
                break;
        }

        await _context.SaveChangesAsync();
    }

    public async Task<TournamentPhase?> GetPhaseAsync(int tournamentId, TournamentPhaseType phaseType)
    {
        return await _context.TournamentPhases
            .FirstOrDefaultAsync(p => p.TournamentId == tournamentId && p.PhaseType == phaseType);
    }

    private List<(TournamentPhaseType PhaseType, int Order)> GetRequiredPhases(TournamentFormat format)
    {
        return format switch
        {
            TournamentFormat.SingleElimination => new List<(TournamentPhaseType, int)>
            {
                (TournamentPhaseType.Registration, 1),
                (TournamentPhaseType.KnockoutStage, 2)
            },

            TournamentFormat.DoubleElimination => new List<(TournamentPhaseType, int)>
            {
                (TournamentPhaseType.Registration, 1),
                (TournamentPhaseType.WinnerBracket, 2),
                (TournamentPhaseType.LoserBracket, 3),
                (TournamentPhaseType.GrandFinal, 4)
            },

            TournamentFormat.GroupStage => new List<(TournamentPhaseType, int)>
            {
                (TournamentPhaseType.Registration, 1),
                (TournamentPhaseType.GroupStage, 2),
                (TournamentPhaseType.Completed, 3)
            },

            TournamentFormat.GroupStageWithSingleElimination => new List<(TournamentPhaseType, int)>
            {
                (TournamentPhaseType.Registration, 1),
                (TournamentPhaseType.GroupStage, 2),
                (TournamentPhaseType.KnockoutStage, 3)
            },

            TournamentFormat.GroupStageWithDoubleElimination => new List<(TournamentPhaseType, int)>
            {
                (TournamentPhaseType.Registration, 1),
                (TournamentPhaseType.GroupStage, 2),
                (TournamentPhaseType.WinnerBracket, 3),
                (TournamentPhaseType.LoserBracket, 4),
                (TournamentPhaseType.GrandFinal, 5)
            },

            _ => new List<(TournamentPhaseType, int)>()
        };
    }

    private string GetPhaseName(TournamentPhaseType phaseType)
    {
        return phaseType switch
        {
            TournamentPhaseType.Registration => "Registrierung",
            TournamentPhaseType.GroupStage => "Gruppenphase",
            TournamentPhaseType.KnockoutStage => "K.O.-Runde",
            TournamentPhaseType.WinnerBracket => "Winner Bracket",
            TournamentPhaseType.LoserBracket => "Loser Bracket",
            TournamentPhaseType.GrandFinal => "Grand Final",
            TournamentPhaseType.Completed => "Abgeschlossen",
            _ => phaseType.ToString()
        };
    }
}
