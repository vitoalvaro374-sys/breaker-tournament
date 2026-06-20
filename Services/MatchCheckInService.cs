using BreakerTournament.Data;
using BreakerTournament.Models;
using Microsoft.EntityFrameworkCore;

namespace BreakerTournament.Services;

public class MatchCheckInService : IMatchCheckInService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<MatchCheckInService> _logger;
    
    // Standardwerte für Check-in-Zeitfenster
    private const int CHECK_IN_OPENS_MINUTES_BEFORE = 30;
    private const int CHECK_IN_CLOSES_MINUTES_AFTER = 5;

    public MatchCheckInService(ApplicationDbContext context, ILogger<MatchCheckInService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public (DateTime? StartTime, DateTime? EndTime) GetCheckInWindow(Match match)
    {
        if (match.ScheduledTime == null)
        {
            return (null, null);
        }

        var startTime = match.ScheduledTime.Value.AddMinutes(-CHECK_IN_OPENS_MINUTES_BEFORE);
        var endTime = match.ScheduledTime.Value.AddMinutes(CHECK_IN_CLOSES_MINUTES_AFTER);
        
        return (startTime, endTime);
    }

    public async Task<bool> IsTeamInMatchAsync(int matchId, int teamId, CancellationToken cancellationToken = default)
    {
        var match = await _context.Matches
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == matchId, cancellationToken);

        if (match == null)
        {
            return false;
        }

        return match.Team1Id == teamId || match.Team2Id == teamId;
    }

    public async Task<(bool IsAllowed, string? ErrorMessage)> CanCheckInAsync(int matchId, CancellationToken cancellationToken = default)
    {
        var match = await _context.Matches
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == matchId, cancellationToken);

        if (match == null)
        {
            return (false, "Match nicht gefunden.");
        }

        // Prüfe, ob Match bereits abgeschlossen oder abgesagt ist
        if (match.Status == MatchStatus.Completed)
        {
            return (false, "Check-in für abgeschlossene Matches nicht möglich.");
        }

        if (match.Status == MatchStatus.Cancelled)
        {
            return (false, "Check-in für abgesagte Matches nicht möglich.");
        }

        // Prüfe, ob Match verschoben ist (ohne neue Spielzeit)
        if (match.Status == MatchStatus.Postponed && match.ScheduledTime == null)
        {
            return (false, "Check-in für verschobene Matches ohne neue Spielzeit nicht möglich.");
        }

        // Prüfe, ob eine Spielzeit gesetzt ist
        if (match.ScheduledTime == null)
        {
            return (false, "Keine Spielzeit für dieses Match festgelegt.");
        }

        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage, MatchCheckInStatus? Status)> CheckInTeamAsync(
        int matchId, 
        int teamId, 
        string? checkedInBy = null, 
        CancellationToken cancellationToken = default)
    {
        // Verwende eine Transaktion für atomare Operationen
        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        
        try
        {
            // Lade Match mit Lock für Update
            var match = await _context.Matches
                .FirstOrDefaultAsync(m => m.Id == matchId, cancellationToken);

            if (match == null)
            {
                return (false, "Match nicht gefunden.", null);
            }

            // Prüfe, ob Team zum Match gehört
            if (!await IsTeamInMatchAsync(matchId, teamId, cancellationToken))
            {
                return (false, "Team gehört nicht zu diesem Match.", null);
            }

            // Prüfe, ob Check-in erlaubt ist
            var (isAllowed, errorMessage) = await CanCheckInAsync(matchId, cancellationToken);
            if (!isAllowed)
            {
                return (false, errorMessage, null);
            }

            // Prüfe Check-in-Zeitfenster
            var (startTime, endTime) = GetCheckInWindow(match);
            var now = DateTime.UtcNow;

            if (startTime == null || endTime == null)
            {
                return (false, "Keine gültige Spielzeit festgelegt.", null);
            }

            if (now < startTime.Value)
            {
                var minutesUntilOpen = (startTime.Value - now).TotalMinutes;
                return (false, $"Check-in öffnet erst in {Math.Ceiling(minutesUntilOpen)} Minuten.", null);
            }

            if (now > endTime.Value)
            {
                return (false, "Check-in-Zeitfenster ist abgelaufen.", null);
            }

            // Prüfe, ob bereits ein Check-in existiert
            var existingCheckIn = await _context.Set<MatchCheckIn>()
                .FirstOrDefaultAsync(c => c.MatchId == matchId && c.TeamId == teamId, cancellationToken);

            if (existingCheckIn != null)
            {
                // Wenn bereits eingecheckt, lehne ab
                if (existingCheckIn.Status == MatchCheckInStatus.CheckedIn || 
                    existingCheckIn.Status == MatchCheckInStatus.Late ||
                    existingCheckIn.Status == MatchCheckInStatus.ManuallyConfirmed)
                {
                    return (false, "Team ist bereits eingecheckt.", existingCheckIn.Status);
                }
            }

            // Bestimme Status (Late wenn nach Matchbeginn)
            var status = now > match.ScheduledTime.Value 
                ? MatchCheckInStatus.Late 
                : MatchCheckInStatus.CheckedIn;

            if (existingCheckIn != null)
            {
                // Aktualisiere bestehenden Check-in
                existingCheckIn.CheckedInAt = now;
                existingCheckIn.CheckedInBy = checkedInBy;
                existingCheckIn.Status = status;
                existingCheckIn.UpdatedAt = now;
            }
            else
            {
                // Erstelle neuen Check-in
                var checkIn = new MatchCheckIn
                {
                    MatchId = matchId,
                    TeamId = teamId,
                    CheckedInAt = now,
                    CheckedInBy = checkedInBy,
                    Status = status,
                    CreatedAt = now,
                    UpdatedAt = now
                };

                _context.Set<MatchCheckIn>().Add(checkIn);
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var statusMessage = status == MatchCheckInStatus.Late 
                ? "Team wurde verspätet eingecheckt." 
                : "Team erfolgreich eingecheckt.";

            _logger.LogInformation(
                "Team {TeamId} hat sich für Match {MatchId} eingecheckt (Status: {Status})", 
                teamId, matchId, status);

            return (true, statusMessage, status);
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Fehler beim Check-in für Team {TeamId} bei Match {MatchId}", teamId, matchId);
            return (false, "Fehler beim Speichern des Check-ins. Möglicherweise existiert bereits ein Eintrag.", null);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Unerwarteter Fehler beim Check-in für Team {TeamId} bei Match {MatchId}", teamId, matchId);
            return (false, "Ein unerwarteter Fehler ist aufgetreten.", null);
        }
    }

    public async Task<MatchCheckIn?> GetCheckInAsync(int matchId, int teamId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<MatchCheckIn>()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.MatchId == matchId && c.TeamId == teamId, cancellationToken);
    }

    public async Task<(bool BothTeamsReady, List<MatchCheckIn> CheckIns)> GetMatchReadinessAsync(
        int matchId, 
        CancellationToken cancellationToken = default)
    {
        var match = await _context.Matches
            .AsNoTracking()
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .FirstOrDefaultAsync(m => m.Id == matchId, cancellationToken);

        if (match == null || match.Team1Id == null || match.Team2Id == null)
        {
            return (false, new List<MatchCheckIn>());
        }

        var checkIns = await _context.Set<MatchCheckIn>()
            .AsNoTracking()
            .Include(c => c.Team)
            .Where(c => c.MatchId == matchId)
            .ToListAsync(cancellationToken);

        var team1CheckedIn = checkIns.Any(c => 
            c.TeamId == match.Team1Id && 
            (c.Status == MatchCheckInStatus.CheckedIn || 
             c.Status == MatchCheckInStatus.Late || 
             c.Status == MatchCheckInStatus.ManuallyConfirmed));

        var team2CheckedIn = checkIns.Any(c => 
            c.TeamId == match.Team2Id && 
            (c.Status == MatchCheckInStatus.CheckedIn || 
             c.Status == MatchCheckInStatus.Late || 
             c.Status == MatchCheckInStatus.ManuallyConfirmed));

        var bothReady = team1CheckedIn && team2CheckedIn;

        return (bothReady, checkIns);
    }

    public async Task<MatchReadinessInfo> GetMatchReadinessInfoAsync(
        Match match,
        CancellationToken cancellationToken = default)
    {
        var info = new MatchReadinessInfo();

        // Berechne Check-in-Zeitfenster
        var window = GetCheckInWindow(match);
        info.CheckInOpensAt = window.StartTime;
        info.CheckInClosesAt = window.EndTime;

        // Prüfe Match-Status - abgeschlossene/abgesagte Matches haben Vorrang
        if (match.Status == MatchStatus.Completed)
        {
            info.Status = MatchReadinessStatus.MatchCompleted;
            return info;
        }

        if (match.Status == MatchStatus.Cancelled)
        {
            info.Status = MatchReadinessStatus.MatchCancelled;
            return info;
        }

        if (match.Status == MatchStatus.Postponed)
        {
            info.Status = MatchReadinessStatus.MatchPostponed;
            return info;
        }

        // Hole Check-ins für beide Teams
        if (match.Team1Id.HasValue)
        {
            info.Team1CheckIn = await GetCheckInAsync(match.Id, match.Team1Id.Value, cancellationToken);
            info.IsTeam1Ready = info.Team1CheckIn != null &&
                (info.Team1CheckIn.Status == MatchCheckInStatus.CheckedIn ||
                 info.Team1CheckIn.Status == MatchCheckInStatus.Late ||
                 info.Team1CheckIn.Status == MatchCheckInStatus.ManuallyConfirmed);
        }

        if (match.Team2Id.HasValue)
        {
            info.Team2CheckIn = await GetCheckInAsync(match.Id, match.Team2Id.Value, cancellationToken);
            info.IsTeam2Ready = info.Team2CheckIn != null &&
                (info.Team2CheckIn.Status == MatchCheckInStatus.CheckedIn ||
                 info.Team2CheckIn.Status == MatchCheckInStatus.Late ||
                 info.Team2CheckIn.Status == MatchCheckInStatus.ManuallyConfirmed);
        }

        var now = DateTime.UtcNow;

        // Prüfe, ob Check-in-Zeitfenster noch nicht geöffnet ist
        if (info.CheckInOpensAt.HasValue && now < info.CheckInOpensAt.Value)
        {
            info.Status = MatchReadinessStatus.CheckInNotOpen;
            return info;
        }

        // Beide Teams bereit - höchste Priorität bei offenen Matches
        if (info.AreBothTeamsReady)
        {
            info.Status = MatchReadinessStatus.BothTeamsReady;
            return info;
        }

        // Prüfe auf verspätete Check-ins
        var matchStarted = match.ScheduledTime.HasValue && now >= match.ScheduledTime.Value;

        if (matchStarted)
        {
            // Team 1 verspätet, Team 2 fehlt
            if (info.IsTeam1Ready && !info.IsTeam2Ready &&
                info.Team1CheckIn?.Status == MatchCheckInStatus.Late)
            {
                info.Status = MatchReadinessStatus.Team1Late;
                return info;
            }

            // Team 2 verspätet, Team 1 fehlt
            if (info.IsTeam2Ready && !info.IsTeam1Ready &&
                info.Team2CheckIn?.Status == MatchCheckInStatus.Late)
            {
                info.Status = MatchReadinessStatus.Team2Late;
                return info;
            }

            // Beide verspätet (wird als "Beide bereit" behandelt, da bereits oben abgedeckt)
        }

        // Check-in-Zeitfenster abgelaufen
        if (info.IsCheckInWindowExpired)
        {
            // Wenn mindestens ein Team fehlt, manuelle Prüfung erforderlich
            if (!info.IsTeam1Ready || !info.IsTeam2Ready)
            {
                info.Status = MatchReadinessStatus.RequiresManualReview;
                return info;
            }

            info.Status = MatchReadinessStatus.CheckInExpired;
            return info;
        }

        // Nur Team 1 bereit
        if (info.IsTeam1Ready && !info.IsTeam2Ready)
        {
            info.Status = MatchReadinessStatus.Team1Ready;
            return info;
        }

        // Nur Team 2 bereit
        if (info.IsTeam2Ready && !info.IsTeam1Ready)
        {
            info.Status = MatchReadinessStatus.Team2Ready;
            return info;
        }

        // Default: Warten auf beide Teams
        info.Status = MatchReadinessStatus.WaitingForBothTeams;
        return info;
    }
}

