using BreakerTournament.Data;
using BreakerTournament.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BreakerTournament.Services;

/// <summary>
/// Background-Service für automatische zeitgesteuerte Benachrichtigungen.
/// </summary>
public class NotificationBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationBackgroundService> _logger;
    private readonly NotificationOptions _options;

    public NotificationBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationBackgroundService> logger,
        IOptions<NotificationOptions> options)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("NotificationBackgroundService ist deaktiviert");
            return;
        }

        _logger.LogInformation("NotificationBackgroundService gestartet (Intervall: {Seconds}s)", _options.CheckIntervalSeconds);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_options.CheckIntervalSeconds));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ProcessNotificationsAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("NotificationBackgroundService wird beendet");
        }
    }

    private async Task ProcessNotificationsAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
            var tokenService = scope.ServiceProvider.GetRequiredService<ICheckInTokenService>();
            var checkInService = scope.ServiceProvider.GetRequiredService<IMatchCheckInService>();

            var now = DateTime.UtcNow;

            // Hole alle relevanten Matches
            var upcomingMatches = await context.Matches
                .Include(m => m.Team1)
                .Include(m => m.Team2)
                .Where(m => m.ScheduledTime.HasValue
                    && m.Status == MatchStatus.Scheduled
                    && m.ScheduledTime.Value > now.AddHours(-2) // Nur Matches der letzten 2h und Zukunft
                    && m.ScheduledTime.Value < now.AddHours(24)) // Nur nächsten 24h
                .ToListAsync(cancellationToken);

            foreach (var match in upcomingMatches)
            {
                try
                {
                    await ProcessMatchNotificationsAsync(
                        match,
                        context,
                        notificationService,
                        tokenService,
                        checkInService,
                        now,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Fehler beim Verarbeiten von Match {MatchId}", match.Id);
                    // Fehler in einem Match dürfen andere Matches nicht blockieren
                }
            }

            // Retry fehlgeschlagener Benachrichtigungen
            await RetryFailedNotificationsAsync(context, notificationService, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler im NotificationBackgroundService");
            // Service läuft weiter trotz Fehler
        }
    }

    private async Task ProcessMatchNotificationsAsync(
        Match match,
        ApplicationDbContext context,
        INotificationService notificationService,
        ICheckInTokenService tokenService,
        IMatchCheckInService checkInService,
        DateTime now,
        CancellationToken cancellationToken)
    {
        if (!match.ScheduledTime.HasValue || match.Team1 == null || match.Team2 == null)
            return;

        var matchTime = match.ScheduledTime.Value;
        var (checkInStart, checkInEnd) = checkInService.GetCheckInWindow(match);

        if (checkInStart == null || checkInEnd == null)
            return;

        // 1. Check-in-Fenster öffnet - Tokens generieren und Links senden
        if (now >= checkInStart.Value && now < checkInStart.Value.AddMinutes(5))
        {
            await SendCheckInLinksAsync(match, tokenService, notificationService, checkInStart.Value, checkInEnd.Value, cancellationToken);
        }

        // 2. Erinnerung X Minuten vor Match, falls noch kein Check-in
        var reminderTime = matchTime.AddMinutes(-_options.ReminderMinutesBeforeMatch);
        if (now >= reminderTime && now < reminderTime.AddMinutes(5))
        {
            await SendCheckInRemindersAsync(match, context, notificationService, matchTime, checkInEnd.Value, cancellationToken);
        }

        // 3. Beide Teams bereit melden
        if (now >= checkInStart.Value && now <= checkInEnd.Value)
        {
            await NotifyIfBothTeamsReadyAsync(match, context, notificationService, matchTime, cancellationToken);
        }

        // 4. Check-in-Zeitfenster abgelaufen - fehlende Teams an Admin melden
        if (now > checkInEnd.Value && now < checkInEnd.Value.AddMinutes(10))
        {
            await NotifyMissingCheckInsAsync(match, context, notificationService, matchTime, cancellationToken);
        }
    }

    private async Task SendCheckInLinksAsync(
        Match match,
        ICheckInTokenService tokenService,
        INotificationService notificationService,
        DateTime checkInStart,
        DateTime checkInEnd,
        CancellationToken cancellationToken)
    {
        if (match.Team1 == null || match.Team2 == null)
            return;

        // Team 1
        var existingToken1 = await tokenService.GetActiveTokenAsync(match.Id, match.Team1.Id, cancellationToken);
        if (existingToken1 == null)
        {
            var (token1, _) = await tokenService.GenerateTokenAsync(match.Id, match.Team1.Id, checkInEnd.AddHours(1), cancellationToken);
            
            await notificationService.NotifyCheckInOpenedAsync(
                match.Id,
                match.Team1.TeamName,
                match.Team2.TeamName,
                match.Team1.CaptainEmail,
                match.Team1.CaptainName,
                match.Round,
                token1,
                match.ScheduledTime!.Value,
                checkInStart,
                checkInEnd,
                cancellationToken);

            _logger.LogInformation("Check-in-Link an Team {TeamName} gesendet (Match {MatchId})", match.Team1.TeamName, match.Id);
        }

        // Team 2
        var existingToken2 = await tokenService.GetActiveTokenAsync(match.Id, match.Team2.Id, cancellationToken);
        if (existingToken2 == null)
        {
            var (token2, _) = await tokenService.GenerateTokenAsync(match.Id, match.Team2.Id, checkInEnd.AddHours(1), cancellationToken);
            
            await notificationService.NotifyCheckInOpenedAsync(
                match.Id,
                match.Team2.TeamName,
                match.Team1.TeamName,
                match.Team2.CaptainEmail,
                match.Team2.CaptainName,
                match.Round,
                token2,
                match.ScheduledTime!.Value,
                checkInStart,
                checkInEnd,
                cancellationToken);

            _logger.LogInformation("Check-in-Link an Team {TeamName} gesendet (Match {MatchId})", match.Team2.TeamName, match.Id);
        }
    }

    private async Task SendCheckInRemindersAsync(
        Match match,
        ApplicationDbContext context,
        INotificationService notificationService,
        DateTime matchTime,
        DateTime checkInEnd,
        CancellationToken cancellationToken)
    {
        if (match.Team1 == null || match.Team2 == null)
            return;

        var checkIns = await context.MatchCheckIns
            .Where(c => c.MatchId == match.Id)
            .ToListAsync(cancellationToken);

        var team1CheckedIn = checkIns.Any(c => c.TeamId == match.Team1.Id && c.Status == MatchCheckInStatus.CheckedIn);
        var team2CheckedIn = checkIns.Any(c => c.TeamId == match.Team2.Id && c.Status == MatchCheckInStatus.CheckedIn);

        // Token holen
        var token1 = await context.MatchCheckInTokens
            .Where(t => t.MatchId == match.Id && t.TeamId == match.Team1.Id && !t.IsRevoked && t.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var token2 = await context.MatchCheckInTokens
            .Where(t => t.MatchId == match.Id && t.TeamId == match.Team2.Id && !t.IsRevoked && t.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        // Team 1 Erinnerung
        if (!team1CheckedIn && token1 != null)
        {
            // Wir können das Token nicht im Klartext abrufen (ist gehashed), daher kein Token in Erinnerung
            await notificationService.NotifyCheckInReminderAsync(
                match.Id,
                match.Team1.TeamName,
                match.Team2.TeamName,
                match.Team1.CaptainEmail,
                match.Team1.CaptainName,
                match.Round,
                string.Empty, // Kein Token verfügbar (ist gehashed)
                matchTime,
                checkInEnd,
                cancellationToken);

            _logger.LogInformation("Check-in-Erinnerung an Team {TeamName} gesendet (Match {MatchId})", match.Team1.TeamName, match.Id);
        }

        // Team 2 Erinnerung
        if (!team2CheckedIn && token2 != null)
        {
            await notificationService.NotifyCheckInReminderAsync(
                match.Id,
                match.Team2.TeamName,
                match.Team1.TeamName,
                match.Team2.CaptainEmail,
                match.Team2.CaptainName,
                match.Round,
                string.Empty,
                matchTime,
                checkInEnd,
                cancellationToken);

            _logger.LogInformation("Check-in-Erinnerung an Team {TeamName} gesendet (Match {MatchId})", match.Team2.TeamName, match.Id);
        }
    }

    private async Task NotifyIfBothTeamsReadyAsync(
        Match match,
        ApplicationDbContext context,
        INotificationService notificationService,
        DateTime matchTime,
        CancellationToken cancellationToken)
    {
        if (match.Team1 == null || match.Team2 == null)
            return;

        var checkIns = await context.MatchCheckIns
            .Where(c => c.MatchId == match.Id && c.Status == MatchCheckInStatus.CheckedIn)
            .ToListAsync(cancellationToken);

        var team1CheckedIn = checkIns.Any(c => c.TeamId == match.Team1.Id);
        var team2CheckedIn = checkIns.Any(c => c.TeamId == match.Team2.Id);

        if (team1CheckedIn && team2CheckedIn)
        {
            await notificationService.NotifyBothTeamsReadyAsync(
                match.Id,
                match.Team1.TeamName,
                match.Team2.TeamName,
                match.Team1.CaptainEmail,
                match.Team2.CaptainEmail,
                match.Round,
                matchTime,
                cancellationToken);

            _logger.LogInformation("Beide Teams bereit für Match {MatchId}", match.Id);
        }
    }

    private async Task NotifyMissingCheckInsAsync(
        Match match,
        ApplicationDbContext context,
        INotificationService notificationService,
        DateTime matchTime,
        CancellationToken cancellationToken)
    {
        if (match.Team1 == null || match.Team2 == null)
            return;

        var checkIns = await context.MatchCheckIns
            .Where(c => c.MatchId == match.Id && c.Status == MatchCheckInStatus.CheckedIn)
            .ToListAsync(cancellationToken);

        var team1CheckedIn = checkIns.Any(c => c.TeamId == match.Team1.Id);
        var team2CheckedIn = checkIns.Any(c => c.TeamId == match.Team2.Id);

        // Team 1 fehlt
        if (!team1CheckedIn)
        {
            await notificationService.NotifyAdminTeamMissingCheckInAsync(
                match.Id,
                match.Team1.TeamName,
                match.Team2.TeamName,
                match.Round,
                matchTime,
                cancellationToken);

            _logger.LogWarning("Team {TeamName} fehlt Check-in für Match {MatchId}", match.Team1.TeamName, match.Id);
        }

        // Team 2 fehlt
        if (!team2CheckedIn)
        {
            await notificationService.NotifyAdminTeamMissingCheckInAsync(
                match.Id,
                match.Team2.TeamName,
                match.Team1.TeamName,
                match.Round,
                matchTime,
                cancellationToken);

            _logger.LogWarning("Team {TeamName} fehlt Check-in für Match {MatchId}", match.Team2.TeamName, match.Id);
        }

        // WICHTIG: Kein automatischer Default Win!
        // Admin muss manuell entscheiden
    }

    private async Task RetryFailedNotificationsAsync(
        ApplicationDbContext context,
        INotificationService notificationService,
        CancellationToken cancellationToken)
    {
        var failedNotifications = await context.NotificationLogs
            .Where(n => !n.Success
                && n.RetryCount < _options.MaximumRetryCount
                && n.CreatedAt > DateTime.UtcNow.AddHours(-24)) // Nur letzte 24h
            .OrderBy(n => n.CreatedAt)
            .Take(10) // Maximal 10 Retries pro Durchlauf
            .ToListAsync(cancellationToken);

        foreach (var notification in failedNotifications)
        {
            try
            {
                // TODO: Retry-Logik würde hier die ursprüngliche Benachrichtigung wiederholen
                // Da wir keine generische Retry-Methode haben, loggen wir nur
                
                notification.RetryCount++;
                await context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Retry {RetryCount}/{MaxRetries} für Benachrichtigung {Type} (ID: {Id})",
                    notification.RetryCount,
                    _options.MaximumRetryCount,
                    notification.NotificationType,
                    notification.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Retry von Benachrichtigung {Id}", notification.Id);
            }
        }
    }
}
