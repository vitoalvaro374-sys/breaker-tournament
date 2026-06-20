using BreakerTournament.Models;

namespace BreakerTournament.Services;

/// <summary>
/// Zentraler Benachrichtigungsservice.
/// Orchestriert E-Mail und Discord-Benachrichtigungen mit Deduplizierung und Fehlerbehandlung.
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// Benachrichtigt über Team-Bestätigung.
    /// </summary>
    Task<bool> NotifyTeamApprovedAsync(
        int teamId,
        string teamName,
        string captainEmail,
        string captainName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Benachrichtigt über Team-Ablehnung.
    /// </summary>
    Task<bool> NotifyTeamRejectedAsync(
        int teamId,
        string teamName,
        string captainEmail,
        string captainName,
        string reason,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Benachrichtigt über neu geplantes Match.
    /// </summary>
    Task<bool> NotifyMatchScheduledAsync(
        int matchId,
        string teamAName,
        string teamBName,
        string teamACaptainEmail,
        string teamBCaptainEmail,
        string roundName,
        DateTime matchTime,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Benachrichtigt über Matchzeit-Änderung.
    /// </summary>
    Task<bool> NotifyMatchTimeChangedAsync(
        int matchId,
        string teamAName,
        string teamBName,
        string teamACaptainEmail,
        string teamBCaptainEmail,
        string roundName,
        DateTime oldTime,
        DateTime newTime,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Benachrichtigt über Check-in-Öffnung mit Token-Link.
    /// Nur per E-Mail!
    /// </summary>
    Task<bool> NotifyCheckInOpenedAsync(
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
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sendet Check-in-Erinnerung mit Token-Link.
    /// Nur per E-Mail!
    /// </summary>
    Task<bool> NotifyCheckInReminderAsync(
        int matchId,
        string teamName,
        string opponentName,
        string captainEmail,
        string captainName,
        string roundName,
        string checkInToken,
        DateTime matchTime,
        DateTime checkInWindowEnd,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Benachrichtigt über erfolgreichen Check-in.
    /// </summary>
    Task<bool> NotifyCheckInCompletedAsync(
        int matchId,
        string teamName,
        string opponentName,
        string captainEmail,
        string captainName,
        string roundName,
        DateTime matchTime,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Benachrichtigt, dass beide Teams eingecheckt haben.
    /// </summary>
    Task<bool> NotifyBothTeamsReadyAsync(
        int matchId,
        string teamAName,
        string teamBName,
        string teamACaptainEmail,
        string teamBCaptainEmail,
        string roundName,
        DateTime matchTime,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Benachrichtigt über Match-Verschiebung.
    /// </summary>
    Task<bool> NotifyMatchPostponedAsync(
        int matchId,
        string teamAName,
        string teamBName,
        string teamACaptainEmail,
        string teamBCaptainEmail,
        string roundName,
        string reason,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Benachrichtigt über Match-Absage.
    /// </summary>
    Task<bool> NotifyMatchCancelledAsync(
        int matchId,
        string teamAName,
        string teamBName,
        string teamACaptainEmail,
        string teamBCaptainEmail,
        string roundName,
        string reason,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Benachrichtigt über veröffentlichtes Ergebnis.
    /// </summary>
    Task<bool> NotifyResultPublishedAsync(
        int matchId,
        string winnerName,
        string loserName,
        string winnerCaptainEmail,
        string loserCaptainEmail,
        int winnerScore,
        int loserScore,
        string roundName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Benachrichtigt über Match-Start (beide Teams bereit, Match beginnt bald).
    /// </summary>
    Task<bool> NotifyMatchStartingSoonAsync(
        int matchId,
        string teamAName,
        string teamBName,
        string roundName,
        DateTime matchTime,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Admin-Benachrichtigung: Team wartet auf Bestätigung.
    /// </summary>
    Task<bool> NotifyAdminTeamPendingApprovalAsync(
        int teamId,
        string teamName,
        int memberCount,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Admin-Benachrichtigung: Team fehlt Check-in.
    /// </summary>
    Task<bool> NotifyAdminTeamMissingCheckInAsync(
        int matchId,
        string teamName,
        string opponentName,
        string roundName,
        DateTime matchTime,
        CancellationToken cancellationToken = default);
}
