using BreakerTournament.Models;

namespace BreakerTournament.Services;

/// <summary>
/// Webhook-Typ für Discord-Benachrichtigungen.
/// </summary>
public enum DiscordWebhookType
{
    /// <summary>
    /// Öffentliche Benachrichtigungen (für alle sichtbar).
    /// </summary>
    Public,

    /// <summary>
    /// Admin-Benachrichtigungen (nur für Admins).
    /// </summary>
    Admin
}

/// <summary>
/// Service für Discord-Benachrichtigungen über Webhooks.
/// </summary>
public interface IDiscordNotificationService
{
    /// <summary>
    /// Gibt an, ob der Discord-Service aktiviert ist.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Sendet eine Discord-Nachricht über den angegebenen Webhook.
    /// </summary>
    /// <param name="webhookType">Webhook-Typ (Public oder Admin).</param>
    /// <param name="message">Die zu sendende Nachricht.</param>
    /// <param name="cancellationToken">Token zum Abbrechen der Operation.</param>
    /// <returns>True, wenn erfolgreich gesendet oder deaktiviert.</returns>
    Task<bool> SendNotificationAsync(
        DiscordWebhookType webhookType,
        DiscordWebhookMessage message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sendet eine einfache Text-Nachricht.
    /// </summary>
    Task<bool> SendSimpleMessageAsync(
        DiscordWebhookType webhookType,
        string content,
        CancellationToken cancellationToken = default);
}
