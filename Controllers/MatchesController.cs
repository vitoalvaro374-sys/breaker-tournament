using Microsoft.AspNetCore.Mvc;
using BreakerTournament.Data;
using BreakerTournament.Models;
using BreakerTournament.ViewModels;
using BreakerTournament.Services;
using Microsoft.EntityFrameworkCore;

namespace BreakerTournament.Controllers;

public class MatchesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ITournamentBracketService _bracketService;
    private readonly IMatchCheckInService _checkInService;

    public MatchesController(
        ApplicationDbContext context, 
        ITournamentBracketService bracketService,
        IMatchCheckInService checkInService)
    {
        _context = context;
        _bracketService = bracketService;
        _checkInService = checkInService;
    }

    public async Task<IActionResult> Schedule(string? round, int? teamId, string? status)
    {
        // Basis-Query
        var query = _context.Matches
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .AsQueryable();

        // Filter nach Runde
        if (!string.IsNullOrWhiteSpace(round))
        {
            query = query.Where(m => m.Round == round);
        }

        // Filter nach Team
        if (teamId.HasValue)
        {
            query = query.Where(m => m.Team1Id == teamId || m.Team2Id == teamId);
        }

        // Filter nach Status
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<MatchStatus>(status, out var statusEnum))
        {
            query = query.Where(m => m.Status == statusEnum);
        }

        var matches = await query
            .OrderBy(m => m.ScheduledTime)
            .ToListAsync();

        var now = DateTime.Now;

        // Berechne Bereitschaftsinformationen für alle Matches
        var scheduleMatches = new List<ScheduleMatch>();
        foreach (var m in matches)
        {
            var readinessInfo = await _checkInService.GetMatchReadinessInfoAsync(m);
            
            scheduleMatches.Add(new ScheduleMatch
            {
                Id = m.Id,
                Round = m.Round,
                ScheduledTime = m.ScheduledTime,
                Team1Name = m.Team1?.TeamName ?? "TBD",
                Team2Name = m.Team2?.TeamName ?? "TBD",
                Team1Id = m.Team1Id,
                Team2Id = m.Team2Id,
                Team1Score = m.Team1Score,
                Team2Score = m.Team2Score,
                BestOf = m.BestOf,
                Status = m.Status.ToString(),
                StreamLink = m.StreamLink,
                WinnerTeamId = m.WinnerTeamId,
                IsCompleted = m.Status == MatchStatus.Completed,
                IsUpcoming = m.Status == MatchStatus.Scheduled && m.ScheduledTime.HasValue && m.ScheduledTime > now,
                IsLive = m.Status == MatchStatus.InProgress,
                ReadinessInfo = readinessInfo
            });
        }

        var viewModel = new ScheduleViewModel
        {
            Matches = scheduleMatches,
            
            AvailableRounds = await _context.Matches
                .Select(m => m.Round)
                .Distinct()
                .OrderBy(r => r)
                .ToListAsync(),
            
            AvailableTeams = await _context.Teams
                .Where(t => t.Status == RegistrationStatus.Approved)
                .OrderBy(t => t.TeamName)
                .Select(t => new TeamFilterItem { Id = t.Id, Name = t.TeamName })
                .ToListAsync(),
            
            SelectedRound = round,
            SelectedTeamId = teamId,
            SelectedStatus = status
        };

        return View(viewModel);
    }

    public async Task<IActionResult> Bracket()
    {
        var tournament = await _context.Tournaments.FirstOrDefaultAsync();
        if (tournament == null)
        {
            return NotFound("Kein Turnier gefunden.");
        }

        var matches = await _context.Matches
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .Where(m => m.TournamentId == tournament.Id)
            .OrderBy(m => m.Round)
            .ThenBy(m => m.Id)
            .ToListAsync();

        if (!matches.Any())
        {
            ViewBag.Message = "Der Turnierbaum wurde noch nicht erstellt.";
            return View(new BracketViewModel());
        }

        // Gruppiere Matches nach Runden
        var roundGroups = matches.GroupBy(m => m.Round).ToList();
        var rounds = new List<BracketRound>();
        int roundNumber = 1;

        foreach (var group in roundGroups)
        {
            var bracketRound = new BracketRound
            {
                RoundName = group.Key,
                RoundNumber = roundNumber++,
                Matches = group.Select(m => new BracketMatch
                {
                    MatchId = m.Id,
                    Team1Name = m.Team1?.TeamName ?? "Noch offen",
                    Team2Name = m.Team2?.TeamName ?? "Noch offen",
                    Team1Id = m.Team1Id,
                    Team2Id = m.Team2Id,
                    Team1Score = m.Team1Score,
                    Team2Score = m.Team2Score,
                    WinnerTeamId = m.WinnerTeamId,
                    Status = m.Status.ToString(),
                    ScheduledTime = m.ScheduledTime,
                    IsCompleted = m.Status == MatchStatus.Completed
                }).ToList()
            };

            rounds.Add(bracketRound);
        }

        var viewModel = new BracketViewModel
        {
            TournamentName = tournament.Name,
            TotalTeams = await _context.Teams.CountAsync(t => t.Status == RegistrationStatus.Approved),
            Rounds = rounds
        };

        return View(viewModel);
    }

    public async Task<IActionResult> Results()
    {
        var matches = await _context.Matches
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .Where(m => m.Status == MatchStatus.Completed)
            .OrderByDescending(m => m.ScheduledTime)
            .ToListAsync();
        
        return View(matches);
    }

    /// <summary>
    /// Öffentliche Matchdetailseite mit Bereitschaftsstatus.
    /// WICHTIG: Zeigt keine sensiblen Daten (Tokens, E-Mails, etc.)
    /// </summary>
    public async Task<IActionResult> Details(int id)
    {
        var match = await _context.Matches
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .Include(m => m.Tournament)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (match == null)
        {
            return NotFound("Match nicht gefunden.");
        }

        // Berechne Bereitschaftsstatus
        var readinessInfo = await _checkInService.GetMatchReadinessInfoAsync(match);

        var viewModel = new MatchDetailViewModel
        {
            MatchId = match.Id,
            Round = match.Round ?? "Unbekannt",
            MatchDateTime = match.ScheduledTime,
            
            // Team 1
            Team1Name = match.Team1?.TeamName ?? "TBD",
            Team1Tag = match.Team1?.Tag ?? "",
            Team1Logo = match.Team1?.LogoPath,
            
            // Team 2
            Team2Name = match.Team2?.TeamName ?? "TBD",
            Team2Tag = match.Team2?.Tag ?? "",
            Team2Logo = match.Team2?.LogoPath,
            
            // Match-Status
            MatchStatus = match.Status,
            
            // Ergebnis (nur bei abgeschlossenen Matches)
            Team1Score = match.Team1Score,
            Team2Score = match.Team2Score,
            
            // Bereitschaftsinformationen
            ReadinessInfo = readinessInfo,
            
            // Stream-Link
            StreamLink = match.StreamLink,
            
            // Turnier
            TournamentName = match.Tournament?.Name ?? "Unbekanntes Turnier",
            TournamentId = match.TournamentId
        };

        return View(viewModel);
    }
}
