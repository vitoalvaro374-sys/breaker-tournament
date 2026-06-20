using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

/// <summary>
/// Konfigurationsoptionen für Discord-Benachrichtigungen.
/// </summary>
public class DiscordOptions
{
    /// <summary>
    /// Der Konfigurationsabschnitt in appsettings.json.
    /// </summary>
    public const string SectionName = "Discord";

    /// <summary>
    /// Gibt an, ob Discord-Benachrichtigungen aktiviert sind.
    /// </summary>
    public bool Enabled { get; set; } = false;

    /// <summary>
    /// Webhook-URL für öffentliche Benachrichtigungen.
    /// WICHTIG: Dies ist ein Secret und darf niemals geloggt werden!
    /// </summary>
    public string PublicWebhookUrl { get; set; } = string.Empty;

    /// <summary>
    /// Webhook-URL für Admin-Benachrichtigungen.
    /// WICHTIG: Dies ist ein Secret und darf niemals geloggt werden!
    /// </summary>
    public string AdminWebhookUrl { get; set; } = string.Empty;

    /// <summary>
    /// Optional: Discord Role-ID zum Erwähnen bei wichtigen Admin-Nachrichten.
    /// </summary>
    public string? MentionRoleId { get; set; }

    /// <summary>
    /// Validiert die Konfiguration.
    /// </summary>
    public bool IsValid()
    {
        if (!Enabled)
            return true;

        // Mindestens eine Webhook-URL muss konfiguriert sein
        return !string.IsNullOrWhiteSpace(PublicWebhookUrl) || 
               !string.IsNullOrWhiteSpace(AdminWebhookUrl);
    }

    /// <summary>
    /// Prüft, ob öffentliche Webhooks konfiguriert sind.
    /// </summary>
    public bool HasPublicWebhook => !string.IsNullOrWhiteSpace(PublicWebhookUrl);

    /// <summary>
    /// Prüft, ob Admin-Webhooks konfiguriert sind.
    /// </summary>
    public bool HasAdminWebhook => !string.IsNullOrWhiteSpace(AdminWebhookUrl);
}
