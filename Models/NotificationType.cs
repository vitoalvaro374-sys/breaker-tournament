namespace BreakerTournament.Models;

/// <summary>
/// Art der Benachrichtigung.
/// </summary>
public enum NotificationType
{
    /// <summary>Team wurde bestätigt</summary>
    TeamApproved,
    
    /// <summary>Team wurde abgelehnt</summary>
    TeamRejected,
    
    /// <summary>Match wurde geplant</summary>
    MatchScheduled,
    
    /// <summary>Matchzeit wurde geändert</summary>
    MatchTimeChanged,
    
    /// <summary>Check-in-Fenster wurde geöffnet</summary>
    CheckInOpened,
    
    /// <summary>Erinnerung für Check-in</summary>
    CheckInReminder,
    
    /// <summary>Check-in erfolgreich</summary>
    CheckInCompleted,
    
    /// <summary>Beide Teams haben eingecheckt</summary>
    BothTeamsReady,
    
    /// <summary>Match beginnt bald</summary>
    MatchStartingSoon,
    
    /// <summary>Match ist live</summary>
    MatchLive,
    
    /// <summary>Match wurde verschoben</summary>
    MatchPostponed,
    
    /// <summary>Match wurde abgesagt</summary>
    MatchCancelled,
    
    /// <summary>Ergebnis wurde veröffentlicht</summary>
    ResultPublished,
    
    /// <summary>Turniersieger steht fest</summary>
    TournamentWinner,
    
    /// <summary>Admin: Team wartet auf Bestätigung</summary>
    AdminTeamPendingApproval,
    
    /// <summary>Admin: Team hat nicht eingecheckt</summary>
    AdminTeamMissingCheckIn,
    
    /// <summary>Admin: Verspäteter Check-in</summary>
    AdminLateCheckIn,
    
    /// <summary>Admin: Match benötigt Prüfung</summary>
    AdminMatchRequiresReview,
    
    /// <summary>Admin: Benachrichtigungsfehler</summary>
    AdminNotificationFailed,
    
    /// <summary>Admin: Kritische Admin-Aktion</summary>
    AdminCriticalAction
}
