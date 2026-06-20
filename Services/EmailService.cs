using BreakerTournament.Models;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace BreakerTournament.Services;

/// <summary>
/// SMTP-basierter E-Mail-Service.
/// </summary>
public class EmailService : IEmailService
{
    private readonly EmailOptions _options;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailOptions> options, ILogger<EmailService> logger)
    {
        _options = options.Value;
        _logger = logger;

        if (_options.Enabled && !_options.IsValid())
        {
            _logger.LogWarning("E-Mail-Service ist aktiviert, aber die Konfiguration ist ungültig. E-Mail-Versand wird deaktiviert.");
            _options.Enabled = false;
        }
    }

    /// <inheritdoc />
    public bool IsEnabled => _options.Enabled;

    /// <inheritdoc />
    public async Task<bool> SendEmailAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (message == null)
        {
            throw new ArgumentNullException(nameof(message));
        }

        if (string.IsNullOrWhiteSpace(message.To))
        {
            _logger.LogWarning("E-Mail-Empfänger fehlt. E-Mail wird nicht gesendet.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(message.Subject))
        {
            _logger.LogWarning("E-Mail-Betreff fehlt für Empfänger {Recipient}. E-Mail wird nicht gesendet.", 
                MaskEmail(message.To));
            return false;
        }

        if (!message.HasBody)
        {
            _logger.LogWarning("E-Mail-Inhalt fehlt für Empfänger {Recipient}. E-Mail wird nicht gesendet.", 
                MaskEmail(message.To));
            return false;
        }

        if (!_options.Enabled)
        {
            _logger.LogInformation("E-Mail-Versand ist deaktiviert. E-Mail an {Recipient} mit Betreff '{Subject}' wird nicht gesendet.",
                MaskEmail(message.To), message.Subject);
            return true; // Bei deaktiviertem Versand als Erfolg behandeln
        }

        try
        {
            using var mailMessage = CreateMailMessage(message);
            using var smtpClient = CreateSmtpClient();

            _logger.LogInformation("Sende E-Mail an {Recipient} mit Betreff '{Subject}'",
                MaskEmail(message.To), message.Subject);

            await smtpClient.SendMailAsync(mailMessage, cancellationToken);

            _logger.LogInformation("E-Mail erfolgreich an {Recipient} gesendet",
                MaskEmail(message.To));

            return true;
        }
        catch (SmtpException ex)
        {
            _logger.LogError(ex, "SMTP-Fehler beim Senden der E-Mail an {Recipient}: {ErrorMessage}",
                MaskEmail(message.To), ex.Message);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unerwarteter Fehler beim Senden der E-Mail an {Recipient}",
                MaskEmail(message.To));
            return false;
        }
    }

    private MailMessage CreateMailMessage(EmailMessage message)
    {
        var mailMessage = new MailMessage
        {
            From = new MailAddress(_options.FromAddress, _options.FromName),
            Subject = message.Subject,
            IsBodyHtml = !string.IsNullOrWhiteSpace(message.HtmlBody)
        };

        // Empfänger
        if (!string.IsNullOrWhiteSpace(message.ToName))
        {
            mailMessage.To.Add(new MailAddress(message.To, message.ToName));
        }
        else
        {
            mailMessage.To.Add(message.To);
        }

        // ReplyTo
        if (!string.IsNullOrWhiteSpace(message.ReplyTo))
        {
            if (!string.IsNullOrWhiteSpace(message.ReplyToName))
            {
                mailMessage.ReplyToList.Add(new MailAddress(message.ReplyTo, message.ReplyToName));
            }
            else
            {
                mailMessage.ReplyToList.Add(message.ReplyTo);
            }
        }

        // Body
        if (!string.IsNullOrWhiteSpace(message.HtmlBody))
        {
            mailMessage.Body = message.HtmlBody;
            mailMessage.IsBodyHtml = true;

            // Klartext als AlternateView hinzufügen, falls vorhanden
            if (!string.IsNullOrWhiteSpace(message.TextBody))
            {
                var plainView = AlternateView.CreateAlternateViewFromString(
                    message.TextBody, 
                    System.Text.Encoding.UTF8, 
                    "text/plain");
                mailMessage.AlternateViews.Add(plainView);
            }
        }
        else if (!string.IsNullOrWhiteSpace(message.TextBody))
        {
            mailMessage.Body = message.TextBody;
            mailMessage.IsBodyHtml = false;
        }

        return mailMessage;
    }

    private SmtpClient CreateSmtpClient()
    {
        return new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = _options.UseSsl,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(_options.Username, _options.Password)
        };
    }

    /// <summary>
    /// Maskiert eine E-Mail-Adresse für Logs.
    /// Beispiel: test@example.com -> t***@e***.com
    /// </summary>
    private static string MaskEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return "[leer]";

        var parts = email.Split('@');
        if (parts.Length != 2)
            return "[ungültig]";

        var localPart = parts[0];
        var domainPart = parts[1];

        var maskedLocal = localPart.Length > 2 
            ? $"{localPart[0]}***" 
            : "***";

        var domainParts = domainPart.Split('.');
        var maskedDomain = domainParts.Length > 1
            ? $"{domainParts[0][0]}***.{domainParts[^1]}"
            : "***";

        return $"{maskedLocal}@{maskedDomain}";
    }
}
