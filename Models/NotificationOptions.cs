namespace BreakerTournament.Models;

/// <summary>
/// Konfigurationsoptionen für automatische Benachrichtigungen.
/// </summary>
public class NotificationOptions
{
    public const string SectionName = "Notifications";

    /// <summary>
    /// Aktiviert oder deaktiviert den automatischen Benachrichtigungsdienst.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Intervall in Sekunden, in dem der Background-Service prüft.
    /// </summary>
    public int CheckIntervalSeconds { get; set; } = 60;

    /// <summary>
    /// Minuten vor Matchbeginn, zu denen Erinnerungen versendet werden.
    /// </summary>
    public int ReminderMinutesBeforeMatch { get; set; } = 10;

    /// <summary>
    /// Maximale Anzahl an Wiederholungsversuchen für fehlgeschlagene Benachrichtigungen.
    /// </summary>
    public int MaximumRetryCount { get; set; } = 3;
}
