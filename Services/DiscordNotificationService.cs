using BreakerTournament.Models;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace BreakerTournament.Services;

/// <summary>
/// Discord Webhook-basierter Benachrichtigungs-Service.
/// </summary>
public class DiscordNotificationService : IDiscordNotificationService
{
    private readonly DiscordOptions _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<DiscordNotificationService> _logger;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    private const int MaxRetryAttempts = 3;
    private const int BaseRetryDelayMs = 1000;

    public DiscordNotificationService(
        IOptions<DiscordOptions> options,
        IHttpClientFactory httpClientFactory,
        ILogger<DiscordNotificationService> logger)
    {
        _options = options.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;

        if (_options.Enabled && !_options.IsValid())
        {
            _logger.LogWarning("Discord-Service ist aktiviert, aber die Konfiguration ist ungültig. Discord-Benachrichtigungen werden deaktiviert.");
            _options.Enabled = false;
        }
    }

    /// <inheritdoc />
    public bool IsEnabled => _options.Enabled;

    /// <inheritdoc />
    public async Task<bool> SendNotificationAsync(
        DiscordWebhookType webhookType,
        DiscordWebhookMessage message,
        CancellationToken cancellationToken = default)
    {
        if (message == null)
        {
            _logger.LogWarning("Discord-Nachricht ist null. Versand wird übersprungen.");
            return false;
        }

        if (!_options.Enabled)
        {
            _logger.LogDebug("Discord-Benachrichtigungen sind deaktiviert. Nachricht wird nicht gesendet.");
            return true; // Bei deaktiviertem Service als Erfolg behandeln
        }

        var webhookUrl = GetWebhookUrl(webhookType);
        if (string.IsNullOrWhiteSpace(webhookUrl))
        {
            _logger.LogWarning("Keine Webhook-URL für {WebhookType} konfiguriert. Nachricht wird nicht gesendet.",
                webhookType);
            return false;
        }

        // Validierung
        if (!ValidateMessage(message))
        {
            _logger.LogWarning("Discord-Nachricht ist ungültig. Versand wird übersprungen.");
            return false;
        }

        return await SendWithRetryAsync(webhookUrl, message, webhookType, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> SendSimpleMessageAsync(
        DiscordWebhookType webhookType,
        string content,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            _logger.LogWarning("Discord-Nachrichteninhalt ist leer. Versand wird übersprungen.");
            return false;
        }

        var message = new DiscordWebhookMessage
        {
            Content = content.Length > 2000 ? content.Substring(0, 2000) : content
        };

        return await SendNotificationAsync(webhookType, message, cancellationToken);
    }

    private string? GetWebhookUrl(DiscordWebhookType webhookType)
    {
        return webhookType switch
        {
            DiscordWebhookType.Public => _options.PublicWebhookUrl,
            DiscordWebhookType.Admin => _options.AdminWebhookUrl,
            _ => null
        };
    }

    private bool ValidateMessage(DiscordWebhookMessage message)
    {
        // Nachricht muss Content oder Embeds haben
        if (string.IsNullOrWhiteSpace(message.Content) && 
            (message.Embeds == null || message.Embeds.Count == 0))
        {
            return false;
        }

        // Content-Länge prüfen
        if (message.Content != null && message.Content.Length > 2000)
        {
            _logger.LogWarning("Discord-Nachricht überschreitet 2000 Zeichen. Wird gekürzt.");
            message.Content = message.Content.Substring(0, 2000);
        }

        // Embeds-Limit prüfen
        if (message.Embeds != null && message.Embeds.Count > 10)
        {
            _logger.LogWarning("Discord-Nachricht enthält mehr als 10 Embeds. Wird auf 10 begrenzt.");
            message.Embeds = message.Embeds.Take(10).ToList();
        }

        return true;
    }

    private async Task<bool> SendWithRetryAsync(
        string webhookUrl,
        DiscordWebhookMessage message,
        DiscordWebhookType webhookType,
        CancellationToken cancellationToken)
    {
        for (int attempt = 1; attempt <= MaxRetryAttempts; attempt++)
        {
            try
            {
                using var httpClient = _httpClientFactory.CreateClient();
                httpClient.Timeout = RequestTimeout;

                _logger.LogInformation("Sende Discord-Benachrichtigung an {WebhookType}-Webhook (Versuch {Attempt}/{Max})",
                    webhookType, attempt, MaxRetryAttempts);

                var response = await httpClient.PostAsJsonAsync(
                    webhookUrl,
                    message,
                    new JsonSerializerOptions
                    {
                        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
                    },
                    cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Discord-Benachrichtigung erfolgreich an {WebhookType}-Webhook gesendet",
                        webhookType);
                    return true;
                }

                // Rate Limiting behandeln
                if (response.StatusCode == (HttpStatusCode)429)
                {
                    _logger.LogWarning("Discord Rate Limit erreicht.");
                    
                    if (attempt < MaxRetryAttempts)
                    {
                        var retryAfter = GetRetryAfter(response);
                        _logger.LogWarning("Warte {RetryAfter}ms vor erneutem Versuch.", retryAfter);
                        
                        await Task.Delay(retryAfter, cancellationToken);
                        continue;
                    }
                    
                    // Max retries erreicht
                    _logger.LogError("Discord Rate Limit konnte nach {MaxAttempts} Versuchen nicht überwunden werden", MaxRetryAttempts);
                    return false;
                }

                // Temporäre Fehler (5xx) wiederholen
                if ((int)response.StatusCode >= 500 && (int)response.StatusCode < 600)
                {
                    _logger.LogWarning("Discord-Server-Fehler {StatusCode}. Wiederholung {Attempt}/{Max}",
                        response.StatusCode, attempt, MaxRetryAttempts);

                    if (attempt < MaxRetryAttempts)
                    {
                        await Task.Delay(BaseRetryDelayMs * attempt, cancellationToken);
                        continue;
                    }
                    
                    // Max retries erreicht
                    _logger.LogError("Discord-Server-Fehler {StatusCode} konnte nach {MaxAttempts} Versuchen nicht behoben werden",
                        response.StatusCode, MaxRetryAttempts);
                    return false;
                }

                // Permanente Fehler (4xx außer 429) nicht wiederholen
                _logger.LogError("Discord-Webhook-Fehler {StatusCode}. Nachricht wird nicht gesendet.",
                    response.StatusCode);
                return false;
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogWarning(ex, "Discord-Anfrage wurde abgebrochen oder hat das Timeout überschritten (Versuch {Attempt}/{Max})",
                    attempt, MaxRetryAttempts);

                if (attempt >= MaxRetryAttempts)
                {
                    return false;
                }

                await Task.Delay(BaseRetryDelayMs * attempt, cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP-Fehler beim Senden der Discord-Benachrichtigung (Versuch {Attempt}/{Max})",
                    attempt, MaxRetryAttempts);

                if (attempt >= MaxRetryAttempts)
                {
                    return false;
                }

                await Task.Delay(BaseRetryDelayMs * attempt, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unerwarteter Fehler beim Senden der Discord-Benachrichtigung");
                return false;
            }
        }

        _logger.LogError("Discord-Benachrichtigung konnte nach {MaxAttempts} Versuchen nicht gesendet werden",
            MaxRetryAttempts);
        return false;
    }

    private int GetRetryAfter(HttpResponseMessage response)
    {
        // Discord sendet Retry-After Header bei Rate Limiting
        if (response.Headers.TryGetValues("Retry-After", out var values))
        {
            var retryAfterValue = values.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(retryAfterValue) && 
                int.TryParse(retryAfterValue, out var seconds))
            {
                // Retry-After ist in Sekunden, wir konvertieren zu Millisekunden
                // Maximal 60 Sekunden warten
                return Math.Min(seconds * 1000, 60000);
            }
        }

        // Fallback: 5 Sekunden
        return 5000;
    }
}
