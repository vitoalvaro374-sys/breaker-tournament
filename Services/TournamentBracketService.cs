using BreakerTournament.Data;
using BreakerTournament.Models;
using Microsoft.EntityFrameworkCore;

namespace BreakerTournament.Services;

public interface ITournamentBracketService
{
    Task<List<Match>> GenerateSingleEliminationBracketAsync(int tournamentId, bool randomSeed = false);
    Task<bool> UpdateMatchWinnerAsync(int matchId, int winnerTeamId);
    string GetRoundName(int totalTeams, int roundNumber);
    int CalculateRequiredRounds(int teamCount);
    List<int> GetBracketStructure(int teamCount);
}

public class TournamentBracketService : ITournamentBracketService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<TournamentBracketService> _logger;

    public TournamentBracketService(ApplicationDbContext context, ILogger<TournamentBracketService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Match>> GenerateSingleEliminationBracketAsync(int tournamentId, bool randomSeed = false)
    {
        var tournament = await _context.Tournaments
            .Include(t => t.Matches)
            .FirstOrDefaultAsync(t => t.Id == tournamentId);

        if (tournament == null)
        {
            throw new ArgumentException("Tournament nicht gefunden", nameof(tournamentId));
        }

        // Hole alle bestätigten Teams
        var teams = await _context.Teams
            .Where(t => t.Status == RegistrationStatus.Approved)
            .ToListAsync();

        if (teams.Count < 2)
        {
            throw new InvalidOperationException("Mindestens 2 Teams erforderlich für einen Turnierbaum.");
        }

        // Zufällige oder gesetzte Reihenfolge
        var seededTeams = randomSeed 
            ? teams.OrderBy(_ => Guid.NewGuid()).ToList() 
            : teams.OrderBy(t => t.TeamName).ToList();

        // Nächste Zweierpotenz berechnen
        int bracketSize = GetNextPowerOfTwo(seededTeams.Count);
        int byesNeeded = bracketSize - seededTeams.Count;

        _logger.LogInformation("Generiere Bracket: {TeamCount} Teams, Bracket-Größe: {BracketSize}, Freilose: {Byes}", 
            seededTeams.Count, bracketSize, byesNeeded);

        var matches = new List<Match>();
        var currentRound = 1;
        var totalRounds = CalculateRequiredRounds(bracketSize);

        // Erste Runde: Erstelle Matches
        var firstRoundMatches = new List<Match>();
        int matchesInFirstRound = bracketSize / 2;

        for (int i = 0; i < matchesInFirstRound; i++)
        {
            var match = new Match
            {
                TournamentId = tournamentId,
                Round = GetRoundName(bracketSize, currentRound),
                BestOf = GetBestOfForRound(totalRounds, currentRound),
                Status = MatchStatus.Scheduled,
                ScheduledTime = tournament.StartDate.AddDays(currentRound - 1)
            };

            // Team 1 (obere Hälfte)
            if (i < seededTeams.Count && i * 2 < seededTeams.Count)
            {
                match.Team1Id = seededTeams[i * 2].Id;
            }

            // Team 2 (untere Hälfte)
            if (i * 2 + 1 < seededTeams.Count)
            {
                match.Team2Id = seededTeams[i * 2 + 1].Id;
            }

            // Wenn ein Team fehlt (Freilos), automatisch Gewinner setzen
            if (match.Team1Id.HasValue && !match.Team2Id.HasValue)
            {
                match.WinnerTeamId = match.Team1Id;
                match.Status = MatchStatus.Completed;
                match.Team1Score = 1;
                match.Team2Score = 0;
            }
            else if (!match.Team1Id.HasValue && match.Team2Id.HasValue)
            {
                match.WinnerTeamId = match.Team2Id;
                match.Status = MatchStatus.Completed;
                match.Team1Score = 0;
                match.Team2Score = 1;
            }

            firstRoundMatches.Add(match);
            matches.Add(match);
        }

        // Folgerunden erstellen (ohne Team-Zuordnung, nur Struktur)
        var previousRoundMatches = firstRoundMatches;
        
        for (int round = 2; round <= totalRounds; round++)
        {
            var roundMatches = new List<Match>();
            int matchesInRound = previousRoundMatches.Count / 2;

            for (int i = 0; i < matchesInRound; i++)
            {
                var match = new Match
                {
                    TournamentId = tournamentId,
                    Round = GetRoundName(bracketSize, round),
                    BestOf = GetBestOfForRound(totalRounds, round),
                    Status = MatchStatus.Scheduled,
                    ScheduledTime = tournament.StartDate.AddDays(round - 1)
                };

                roundMatches.Add(match);
                matches.Add(match);
            }

            previousRoundMatches = roundMatches;
        }

        // Speichere alle Matches
        await _context.Matches.AddRangeAsync(matches);
        await _context.SaveChangesAsync();

        // Propagiere Gewinner aus Freilos-Matches
        await PropagateByeWinnersAsync(matches);

        return matches;
    }

    public async Task<bool> UpdateMatchWinnerAsync(int matchId, int winnerTeamId)
    {
        var match = await _context.Matches
            .Include(m => m.Tournament)
                .ThenInclude(t => t.Matches)
            .FirstOrDefaultAsync(m => m.Id == matchId);

        if (match == null) return false;

        // Validiere, dass der Gewinner einer der beiden Teams ist
        if (winnerTeamId != match.Team1Id && winnerTeamId != match.Team2Id)
        {
            throw new InvalidOperationException("Gewinner muss eines der beiden Teams sein.");
        }

        match.WinnerTeamId = winnerTeamId;
        match.Status = MatchStatus.Completed;

        await _context.SaveChangesAsync();

        // Propagiere Gewinner zur nächsten Runde
        await PropagateWinnerToNextRoundAsync(match);

        return true;
    }

    private async Task PropagateByeWinnersAsync(List<Match> allMatches)
    {
        var completedMatches = allMatches.Where(m => m.WinnerTeamId.HasValue && m.Status == MatchStatus.Completed).ToList();
        
        foreach (var match in completedMatches)
        {
            await PropagateWinnerToNextRoundAsync(match);
        }
    }

    private async Task PropagateWinnerToNextRoundAsync(Match completedMatch)
    {
        if (!completedMatch.WinnerTeamId.HasValue) return;

        // Finde alle Matches des Turniers
        var allMatches = await _context.Matches
            .Where(m => m.TournamentId == completedMatch.TournamentId)
            .OrderBy(m => m.Round)
            .ThenBy(m => m.Id)
            .ToListAsync();

        // Finde das Match der nächsten Runde
        var currentRoundMatches = allMatches.Where(m => m.Round == completedMatch.Round).OrderBy(m => m.Id).ToList();
        var currentMatchIndex = currentRoundMatches.IndexOf(completedMatch);
        
        if (currentMatchIndex == -1) return;

        // Bestimme nächste Runde
        var nextRoundName = GetNextRoundName(completedMatch.Round);
        if (nextRoundName == null) return; // Finale wurde gewonnen

        var nextRoundMatches = allMatches.Where(m => m.Round == nextRoundName).OrderBy(m => m.Id).ToList();
        if (!nextRoundMatches.Any()) return;

        // Bestimme, in welches Match der nächsten Runde der Gewinner kommt
        int nextMatchIndex = currentMatchIndex / 2;
        if (nextMatchIndex >= nextRoundMatches.Count) return;

        var nextMatch = nextRoundMatches[nextMatchIndex];

        // Setze den Gewinner in das richtige Team-Slot
        if (currentMatchIndex % 2 == 0)
        {
            // Gerade Index → Team1
            nextMatch.Team1Id = completedMatch.WinnerTeamId;
        }
        else
        {
            // Ungerade Index → Team2
            nextMatch.Team2Id = completedMatch.WinnerTeamId;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Gewinner von Match {MatchId} ({Winner}) zu Match {NextMatchId} propagiert", 
            completedMatch.Id, completedMatch.WinnerTeamId, nextMatch.Id);
    }

    public string GetRoundName(int totalTeams, int roundNumber)
    {
        int totalRounds = CalculateRequiredRounds(totalTeams);
        int roundsFromEnd = totalRounds - roundNumber + 1;

        return roundsFromEnd switch
        {
            1 => "Finale",
            2 => "Halbfinale",
            3 => "Viertelfinale",
            4 => "Achtelfinale",
            5 => "Runde der letzten 32",
            _ => $"Runde {roundNumber}"
        };
    }

    private string? GetNextRoundName(string currentRound)
    {
        return currentRound switch
        {
            "Runde der letzten 32" => "Achtelfinale",
            "Achtelfinale" => "Viertelfinale",
            "Viertelfinale" => "Halbfinale",
            "Halbfinale" => "Finale",
            "Finale" => null,
            _ => null
        };
    }

    public int CalculateRequiredRounds(int teamCount)
    {
        return (int)Math.Ceiling(Math.Log2(teamCount));
    }

    public List<int> GetBracketStructure(int teamCount)
    {
        int bracketSize = GetNextPowerOfTwo(teamCount);
        var structure = new List<int>();
        int rounds = CalculateRequiredRounds(bracketSize);

        for (int i = 0; i < rounds; i++)
        {
            structure.Add(bracketSize / (int)Math.Pow(2, i + 1));
        }

        return structure;
    }

    private int GetNextPowerOfTwo(int n)
    {
        if (n <= 2) return 2;
        if (n <= 4) return 4;
        if (n <= 8) return 8;
        if (n <= 16) return 16;
        if (n <= 32) return 32;
        return 64; // Maximum unterstützt
    }

    private int GetBestOfForRound(int totalRounds, int currentRound)
    {
        int roundsFromEnd = totalRounds - currentRound + 1;

        return roundsFromEnd switch
        {
            1 => 5,  // Finale: Best of 5
            2 => 5,  // Halbfinale: Best of 5
            3 => 3,  // Viertelfinale: Best of 3
            _ => 1   // Frühe Runden: Best of 1
        };
    }
}
