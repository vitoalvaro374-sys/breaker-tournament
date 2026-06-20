using BreakerTournament.Models;

namespace BreakerTournament.Services;

/// <summary>
/// Service zum Versenden von E-Mails.
/// </summary>
public interface IEmailService
{
    /// <summary>
    /// Sendet eine E-Mail asynchron.
    /// </summary>
    /// <param name="message">Die zu sendende E-Mail-Nachricht.</param>
    /// <param name="cancellationToken">Token zum Abbrechen der Operation.</param>
    /// <returns>True, wenn die E-Mail erfolgreich gesendet wurde oder der Versand deaktiviert ist.</returns>
    Task<bool> SendEmailAsync(EmailMessage message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gibt an, ob der E-Mail-Versand aktiviert ist.
    /// </summary>
    bool IsEnabled { get; }
}
