namespace BreakerTournament.Models;

/// <summary>
/// Bereitschaftsstatus eines Matches basierend auf Check-ins und Match-Status.
/// Wird dynamisch berechnet, nicht in der Datenbank gespeichert.
/// </summary>
public enum MatchReadinessStatus
{
    /// <summary>
    /// Check-in-Zeitfenster ist noch nicht geöffnet.
    /// </summary>
    CheckInNotOpen,

    /// <summary>
    /// Warten auf beide Teams - keines hat eingecheckt.
    /// </summary>
    WaitingForBothTeams,

    /// <summary>
    /// Nur Team 1 hat eingecheckt, Team 2 fehlt noch.
    /// </summary>
    Team1Ready,

    /// <summary>
    /// Nur Team 2 hat eingecheckt, Team 1 fehlt noch.
    /// </summary>
    Team2Ready,

    /// <summary>
    /// Beide Teams haben erfolgreich eingecheckt - Match ist bereit.
    /// </summary>
    BothTeamsReady,

    /// <summary>
    /// Team 1 ist verspätet (nach Matchbeginn eingecheckt).
    /// </summary>
    Team1Late,

    /// <summary>
    /// Team 2 ist verspätet (nach Matchbeginn eingecheckt).
    /// </summary>
    Team2Late,

    /// <summary>
    /// Check-in-Zeitfenster ist abgelaufen, mindestens ein Team fehlt.
    /// </summary>
    CheckInExpired,

    /// <summary>
    /// Match benötigt manuelle Prüfung durch Administrator.
    /// Z.B. wenn ein Team nach Zeitfenster-Ende fehlt.
    /// </summary>
    RequiresManualReview,

    /// <summary>
    /// Match wurde abgeschlossen (Ergebnis vorhanden).
    /// </summary>
    MatchCompleted,

    /// <summary>
    /// Match wurde abgesagt.
    /// </summary>
    MatchCancelled,

    /// <summary>
    /// Match wurde verschoben.
    /// </summary>
    MatchPostponed
}
