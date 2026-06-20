namespace BreakerTournament.Models;

/// <summary>
/// Zusammenfassung der Bereitschaftsinformationen für ein Match.
/// Wird dynamisch berechnet und nicht in der Datenbank gespeichert.
/// </summary>
public class MatchReadinessInfo
{
    /// <summary>
    /// Gesamtstatus der Match-Bereitschaft.
    /// </summary>
    public MatchReadinessStatus Status { get; set; }

    /// <summary>
    /// Ist Team 1 bereit (eingecheckt)?
    /// </summary>
    public bool IsTeam1Ready { get; set; }

    /// <summary>
    /// Ist Team 2 bereit (eingecheckt)?
    /// </summary>
    public bool IsTeam2Ready { get; set; }

    /// <summary>
    /// Sind beide Teams bereit?
    /// </summary>
    public bool AreBothTeamsReady => IsTeam1Ready && IsTeam2Ready;

    /// <summary>
    /// Check-in-Informationen für Team 1, falls vorhanden.
    /// </summary>
    public MatchCheckIn? Team1CheckIn { get; set; }

    /// <summary>
    /// Check-in-Informationen für Team 2, falls vorhanden.
    /// </summary>
    public MatchCheckIn? Team2CheckIn { get; set; }

    /// <summary>
    /// Zeitpunkt, zu dem das Check-in-Zeitfenster öffnet.
    /// </summary>
    public DateTime? CheckInOpensAt { get; set; }

    /// <summary>
    /// Zeitpunkt, zu dem das Check-in-Zeitfenster schließt.
    /// </summary>
    public DateTime? CheckInClosesAt { get; set; }

    /// <summary>
    /// Ist das Check-in-Zeitfenster aktuell geöffnet?
    /// </summary>
    public bool IsCheckInWindowOpen
    {
        get
        {
            if (!CheckInOpensAt.HasValue || !CheckInClosesAt.HasValue)
                return false;

            var now = DateTime.UtcNow;
            return now >= CheckInOpensAt.Value && now <= CheckInClosesAt.Value;
        }
    }

    /// <summary>
    /// Ist das Check-in-Zeitfenster bereits abgelaufen?
    /// </summary>
    public bool IsCheckInWindowExpired
    {
        get
        {
            if (!CheckInClosesAt.HasValue)
                return false;

            return DateTime.UtcNow > CheckInClosesAt.Value;
        }
    }

    /// <summary>
    /// Benutzerfreundliche Beschreibung des Status (deutsch).
    /// </summary>
    public string StatusDescription => Status switch
    {
        MatchReadinessStatus.CheckInNotOpen => "Check-in noch nicht geöffnet",
        MatchReadinessStatus.WaitingForBothTeams => "Warten auf beide Teams",
        MatchReadinessStatus.Team1Ready => "Team 1 bereit",
        MatchReadinessStatus.Team2Ready => "Team 2 bereit",
        MatchReadinessStatus.BothTeamsReady => "Beide Teams bereit",
        MatchReadinessStatus.Team1Late => "Team 1 verspätet",
        MatchReadinessStatus.Team2Late => "Team 2 verspätet",
        MatchReadinessStatus.CheckInExpired => "Check-in-Zeit abgelaufen",
        MatchReadinessStatus.RequiresManualReview => "Manuelle Prüfung erforderlich",
        MatchReadinessStatus.MatchCompleted => "Match abgeschlossen",
        MatchReadinessStatus.MatchCancelled => "Match abgesagt",
        MatchReadinessStatus.MatchPostponed => "Match verschoben",
        _ => "Unbekannter Status"
    };

    /// <summary>
    /// CSS-Klasse für Badge-Darstellung.
    /// </summary>
    public string BadgeClass => Status switch
    {
        MatchReadinessStatus.BothTeamsReady => "bg-success",
        MatchReadinessStatus.Team1Ready or MatchReadinessStatus.Team2Ready => "bg-info",
        MatchReadinessStatus.Team1Late or MatchReadinessStatus.Team2Late => "bg-warning",
        MatchReadinessStatus.CheckInExpired or MatchReadinessStatus.RequiresManualReview => "bg-danger",
        MatchReadinessStatus.MatchCompleted => "bg-secondary",
        MatchReadinessStatus.MatchCancelled => "bg-dark",
        MatchReadinessStatus.MatchPostponed => "bg-secondary",
        MatchReadinessStatus.CheckInNotOpen => "bg-light text-dark",
        MatchReadinessStatus.WaitingForBothTeams => "bg-primary",
        _ => "bg-secondary"
    };

    /// <summary>
    /// Bootstrap-Icon für den Status.
    /// </summary>
    public string Icon => Status switch
    {
        MatchReadinessStatus.BothTeamsReady => "bi-check-circle-fill",
        MatchReadinessStatus.Team1Ready or MatchReadinessStatus.Team2Ready => "bi-check-circle",
        MatchReadinessStatus.Team1Late or MatchReadinessStatus.Team2Late => "bi-clock-history",
        MatchReadinessStatus.CheckInExpired => "bi-hourglass-bottom",
        MatchReadinessStatus.RequiresManualReview => "bi-exclamation-triangle-fill",
        MatchReadinessStatus.MatchCompleted => "bi-trophy-fill",
        MatchReadinessStatus.MatchCancelled => "bi-x-circle-fill",
        MatchReadinessStatus.MatchPostponed => "bi-calendar-x",
        MatchReadinessStatus.CheckInNotOpen => "bi-hourglass-split",
        MatchReadinessStatus.WaitingForBothTeams => "bi-hourglass",
        _ => "bi-question-circle"
    };
}
