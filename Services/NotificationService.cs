using BreakerTournament.Data;
using BreakerTournament.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BreakerTournament.Services;

/// <summary>
/// Zentraler Benachrichtigungsservice mit Deduplizierung und unabhängiger Fehlerbehandlung.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _context;
    private readonly IEmailService _emailService;
    private readonly IDiscordNotificationService _discordService;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        ApplicationDbContext context,
        IEmailService emailService,
        IDiscordNotificationService discordService,
        ILogger<NotificationService> logger)
    {
        _context = context;
        _emailService = emailService;
        _discordService = discordService;
        _logger = logger;
    }

    public async Task<bool> NotifyTeamApprovedAsync(
        int teamId,
        string teamName,
        string captainEmail,
        string captainName,
        CancellationToken cancellationToken = default)
    {
        var emailSuccess = await SendNotificationAsync(
            NotificationType.TeamApproved,
            NotificationChannel.Email,
            captainEmail,
            RelatedEntityType.Team,
            teamId,
            async () =>
            {
                var message = EmailTemplates.TeamApproved(captainEmail, captainName, teamName);
                return await _emailService.SendEmailAsync(message, cancellationToken);
            },
            cancellationToken);

        var discordSuccess = await SendNotificationAsync(
            NotificationType.TeamApproved,
            NotificationChannel.Discord,
            "public",
            RelatedEntityType.Team,
            teamId,
            async () =>
            {
                var message = DiscordNotificationTemplates.TeamApproved(teamName);
                return await _discordService.SendNotificationAsync(
                    DiscordWebhookType.Public,
                    message,
                    cancellationToken);
            },
            cancellationToken);

        return emailSuccess || discordSuccess;
    }

    public async Task<bool> NotifyTeamRejectedAsync(
        int teamId,
        string teamName,
        string captainEmail,
        string captainName,
        string reason,
        CancellationToken cancellationToken = default)
    {
        return await SendNotificationAsync(
            NotificationType.TeamRejected,
            NotificationChannel.Email,
            captainEmail,
            RelatedEntityType.Team,
            teamId,
            async () =>
            {
                var message = EmailTemplates.TeamRejected(captainEmail, captainName, teamName, reason);
                return await _emailService.SendEmailAsync(message, cancellationToken);
            },
            cancellationToken);
    }

    public async Task<bool> NotifyMatchScheduledAsync(
        int matchId,
        string teamAName,
        string teamBName,
        string teamACaptainEmail,
        string teamBCaptainEmail,
        string roundName,
        DateTime matchTime,
        CancellationToken cancellationToken = default)
    {
        // Team A Email
        var emailA = await SendNotificationAsync(
            NotificationType.MatchScheduled,
            NotificationChannel.Email,
            teamACaptainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.MatchScheduled(teamACaptainEmail, "", teamAName, teamBName, roundName, matchTime);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);

        // Team B Email
        var emailB = await SendNotificationAsync(
            NotificationType.MatchScheduled,
            NotificationChannel.Email,
            teamBCaptainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.MatchScheduled(teamBCaptainEmail, "", teamBName, teamAName, roundName, matchTime);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);

        // Discord
        var discord = await SendNotificationAsync(
            NotificationType.MatchScheduled,
            NotificationChannel.Discord,
            "public",
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = DiscordNotificationTemplates.MatchScheduled(teamAName, teamBName, roundName, matchTime);
                return await _discordService.SendNotificationAsync(DiscordWebhookType.Public, msg, cancellationToken);
            },
            cancellationToken);

        return emailA || emailB || discord;
    }

    public async Task<bool> NotifyMatchTimeChangedAsync(
        int matchId,
        string teamAName,
        string teamBName,
        string teamACaptainEmail,
        string teamBCaptainEmail,
        string roundName,
        DateTime oldTime,
        DateTime newTime,
        CancellationToken cancellationToken = default)
    {
        var emailA = await SendNotificationAsync(
            NotificationType.MatchTimeChanged,
            NotificationChannel.Email,
            teamACaptainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.MatchTimeChanged(teamACaptainEmail, "", teamAName, teamBName, roundName, oldTime, newTime);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);

        var emailB = await SendNotificationAsync(
            NotificationType.MatchTimeChanged,
            NotificationChannel.Email,
            teamBCaptainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.MatchTimeChanged(teamBCaptainEmail, "", teamBName, teamAName, roundName, oldTime, newTime);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);

        return emailA || emailB;
    }

    public async Task<bool> NotifyCheckInOpenedAsync(
        int matchId,
        string teamName,
        string opponentName,
        string captainEmail,
        string captainName,
        string roundName,
        string checkInToken,
        DateTime matchTime,
        DateTime checkInWindowStart,
        DateTime checkInWindowEnd,
        CancellationToken cancellationToken = default)
    {
        var checkInUrl = $"https://localhost:5001/check-in?token={checkInToken}";
        
        return await SendNotificationAsync(
            NotificationType.CheckInOpened,
            NotificationChannel.Email,
            captainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.CheckInLink(captainEmail, captainName, teamName, opponentName, roundName, matchTime, checkInUrl, checkInWindowStart, checkInWindowEnd);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);
    }

    public async Task<bool> NotifyCheckInReminderAsync(
        int matchId,
        string teamName,
        string opponentName,
        string captainEmail,
        string captainName,
        string roundName,
        string checkInToken,
        DateTime matchTime,
        DateTime checkInWindowEnd,
        CancellationToken cancellationToken = default)
    {
        return await SendNotificationAsync(
            NotificationType.CheckInReminder,
            NotificationChannel.Email,
            captainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.CheckInReminder(captainEmail, captainName, teamName, opponentName, roundName, matchTime, checkInWindowEnd);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);
    }

    public async Task<bool> NotifyCheckInCompletedAsync(
        int matchId,
        string teamName,
        string opponentName,
        string captainEmail,
        string captainName,
        string roundName,
        DateTime matchTime,
        CancellationToken cancellationToken = default)
    {
        return await SendNotificationAsync(
            NotificationType.CheckInCompleted,
            NotificationChannel.Email,
            captainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.CheckInSuccessful(captainEmail, captainName, teamName, opponentName, roundName, matchTime);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);
    }

    public async Task<bool> NotifyBothTeamsReadyAsync(
        int matchId,
        string teamAName,
        string teamBName,
        string teamACaptainEmail,
        string teamBCaptainEmail,
        string roundName,
        DateTime matchTime,
        CancellationToken cancellationToken = default)
    {
        var emailA = await SendNotificationAsync(
            NotificationType.BothTeamsReady,
            NotificationChannel.Email,
            teamACaptainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.BothTeamsReady(teamACaptainEmail, "", teamAName, teamBName, roundName, matchTime);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);

        var emailB = await SendNotificationAsync(
            NotificationType.BothTeamsReady,
            NotificationChannel.Email,
            teamBCaptainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.BothTeamsReady(teamBCaptainEmail, "", teamBName, teamAName, roundName, matchTime);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);

        var discord = await SendNotificationAsync(
            NotificationType.BothTeamsReady,
            NotificationChannel.Discord,
            "public",
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = DiscordNotificationTemplates.BothTeamsReady(teamAName, teamBName, roundName);
                return await _discordService.SendNotificationAsync(DiscordWebhookType.Public, msg, cancellationToken);
            },
            cancellationToken);

        return emailA || emailB || discord;
    }

    public async Task<bool> NotifyMatchPostponedAsync(
        int matchId,
        string teamAName,
        string teamBName,
        string teamACaptainEmail,
        string teamBCaptainEmail,
        string roundName,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var emailA = await SendNotificationAsync(
            NotificationType.MatchPostponed,
            NotificationChannel.Email,
            teamACaptainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.MatchPostponed(teamACaptainEmail, "", teamAName, teamBName, roundName, DateTime.UtcNow, reason);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);

        var emailB = await SendNotificationAsync(
            NotificationType.MatchPostponed,
            NotificationChannel.Email,
            teamBCaptainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.MatchPostponed(teamBCaptainEmail, "", teamBName, teamAName, roundName, DateTime.UtcNow, reason);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);

        return emailA || emailB;
    }

    public async Task<bool> NotifyMatchCancelledAsync(
        int matchId,
        string teamAName,
        string teamBName,
        string teamACaptainEmail,
        string teamBCaptainEmail,
        string roundName,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var emailA = await SendNotificationAsync(
            NotificationType.MatchCancelled,
            NotificationChannel.Email,
            teamACaptainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.MatchCancelled(teamACaptainEmail, "", teamAName, teamBName, roundName, reason);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);

        var emailB = await SendNotificationAsync(
            NotificationType.MatchCancelled,
            NotificationChannel.Email,
            teamBCaptainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.MatchCancelled(teamBCaptainEmail, "", teamBName, teamAName, roundName, reason);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);

        return emailA || emailB;
    }

    public async Task<bool> NotifyResultPublishedAsync(
        int matchId,
        string winnerName,
        string loserName,
        string winnerCaptainEmail,
        string loserCaptainEmail,
        int winnerScore,
        int loserScore,
        string roundName,
        CancellationToken cancellationToken = default)
    {
        var emailWinner = await SendNotificationAsync(
            NotificationType.ResultPublished,
            NotificationChannel.Email,
            winnerCaptainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.ResultPublished(winnerCaptainEmail, "", winnerName, loserName, roundName, winnerScore, loserScore, true);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);

        var emailLoser = await SendNotificationAsync(
            NotificationType.ResultPublished,
            NotificationChannel.Email,
            loserCaptainEmail,
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = EmailTemplates.ResultPublished(loserCaptainEmail, "", loserName, winnerName, roundName, loserScore, winnerScore, false);
                return await _emailService.SendEmailAsync(msg, cancellationToken);
            },
            cancellationToken);

        var discord = await SendNotificationAsync(
            NotificationType.ResultPublished,
            NotificationChannel.Discord,
            "public",
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = DiscordNotificationTemplates.ResultPublished(winnerName, loserName, winnerScore, loserScore, roundName);
                return await _discordService.SendNotificationAsync(DiscordWebhookType.Public, msg, cancellationToken);
            },
            cancellationToken);

        return emailWinner || emailLoser || discord;
    }

    public async Task<bool> NotifyMatchStartingSoonAsync(
        int matchId,
        string teamAName,
        string teamBName,
        string roundName,
        DateTime matchTime,
        CancellationToken cancellationToken = default)
    {
        return await SendNotificationAsync(
            NotificationType.MatchStartingSoon,
            NotificationChannel.Discord,
            "public",
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = DiscordNotificationTemplates.MatchStartingSoon(teamAName, teamBName, roundName, matchTime);
                return await _discordService.SendNotificationAsync(DiscordWebhookType.Public, msg, cancellationToken);
            },
            cancellationToken);
    }

    public async Task<bool> NotifyAdminTeamPendingApprovalAsync(
        int teamId,
        string teamName,
        int memberCount,
        CancellationToken cancellationToken = default)
    {
        return await SendNotificationAsync(
            NotificationType.AdminTeamPendingApproval,
            NotificationChannel.Discord,
            "admin",
            RelatedEntityType.Team,
            teamId,
            async () =>
            {
                var msg = DiscordNotificationTemplates.TeamPendingApproval(teamName, memberCount);
                return await _discordService.SendNotificationAsync(DiscordWebhookType.Admin, msg, cancellationToken);
            },
            cancellationToken);
    }

    public async Task<bool> NotifyAdminTeamMissingCheckInAsync(
        int matchId,
        string teamName,
        string opponentName,
        string roundName,
        DateTime matchTime,
        CancellationToken cancellationToken = default)
    {
        return await SendNotificationAsync(
            NotificationType.AdminTeamMissingCheckIn,
            NotificationChannel.Discord,
            "admin",
            RelatedEntityType.Match,
            matchId,
            async () =>
            {
                var msg = DiscordNotificationTemplates.TeamMissingCheckIn(teamName, opponentName, roundName, matchTime);
                return await _discordService.SendNotificationAsync(DiscordWebhookType.Admin, msg, cancellationToken);
            },
            cancellationToken);
    }

    /// <summary>
    /// Generische Methode mit Deduplizierung und unabhängiger Fehlerbehandlung.
    /// </summary>
    private async Task<bool> SendNotificationAsync(
        NotificationType notificationType,
        NotificationChannel channel,
        string recipient,
        RelatedEntityType entityType,
        int? entityId,
        Func<Task<bool>> sendAction,
        CancellationToken cancellationToken)
    {
        var deduplicationKey = CreateDeduplicationKey(notificationType, channel, recipient, entityType, entityId);

        // Prüfe ob bereits erfolgreich versendet
        var existing = await _context.NotificationLogs
            .Where(l => l.DeduplicationKey == deduplicationKey && l.Success)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing != null)
        {
            _logger.LogInformation("Benachrichtigung bereits versendet: {Type} via {Channel}", notificationType, channel);
            return true;
        }

        // Maskiere E-Mail für Speicherung
        var maskedRecipient = channel == NotificationChannel.Email ? MaskEmail(recipient) : recipient;

        var log = new NotificationLog
        {
            NotificationType = notificationType,
            Channel = channel,
            Recipient = maskedRecipient,
            RelatedEntityType = entityType,
            RelatedEntityId = entityId,
            DeduplicationKey = deduplicationKey,
            RetryCount = 0,
            Success = false,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            var success = await sendAction();

            if (success)
            {
                log.Success = true;
                log.SentAt = DateTime.UtcNow;
                _logger.LogInformation("Benachrichtigung versendet: {Type} via {Channel}", notificationType, channel);
            }
            else
            {
                log.ErrorMessage = "Service gab false zurück";
                _logger.LogWarning("Benachrichtigung fehlgeschlagen: {Type} via {Channel}", notificationType, channel);
            }

            _context.NotificationLogs.Add(log);
            await _context.SaveChangesAsync(cancellationToken);

            return success;
        }
        catch (Exception ex)
        {
            log.ErrorMessage = SanitizeErrorMessage(ex.Message);
            _context.NotificationLogs.Add(log);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogError(ex, "Fehler beim Versenden: {Type} via {Channel}", notificationType, channel);
            return false;
        }
    }

    private string CreateDeduplicationKey(
        NotificationType type,
        NotificationChannel channel,
        string recipient,
        RelatedEntityType entityType,
        int? entityId)
    {
        return $"{type}_{channel}_{recipient}_{entityType}_{entityId ?? 0}";
    }

    private string SanitizeErrorMessage(string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(errorMessage))
            return string.Empty;

        if (errorMessage.Length > 2000)
            errorMessage = errorMessage.Substring(0, 1997) + "...";

        // Entferne 32+ Zeichen Tokens
        var sanitized = System.Text.RegularExpressions.Regex.Replace(
            errorMessage,
            @"\b[a-zA-Z0-9]{32,}\b",
            "[TOKEN_REMOVED]");

        // Entferne URLs mit token Parameter
        sanitized = System.Text.RegularExpressions.Regex.Replace(
            sanitized,
            @"https?://[^\s]+\?[^\s]*token[^\s]*",
            "[URL_WITH_TOKEN_REMOVED]",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        return sanitized;
    }

    private static string MaskEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return "[leer]";

        var parts = email.Split('@');
        if (parts.Length != 2)
            return "[ungültig]";

        var localPart = parts[0];
        var domainPart = parts[1];

        var maskedLocal = localPart.Length > 2 ? $"{localPart[0]}***" : "***";

        var domainParts = domainPart.Split('.');
        var maskedDomain = domainParts.Length > 1
            ? $"{domainParts[0][0]}***.{domainParts[^1]}"
            : "***";

        return $"{maskedLocal}@{maskedDomain}";
    }
}
