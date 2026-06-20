using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

/// <summary>
/// Konfigurationsoptionen für den E-Mail-Service.
/// </summary>
public class EmailOptions
{
    /// <summary>
    /// Der Konfigurationsabschnitt in appsettings.json.
    /// </summary>
    public const string SectionName = "Email";

    /// <summary>
    /// Gibt an, ob der E-Mail-Versand aktiviert ist.
    /// </summary>
    public bool Enabled { get; set; } = false;

    /// <summary>
    /// SMTP-Server-Host.
    /// </summary>
    public string Host { get; set; } = string.Empty;

    /// <summary>
    /// SMTP-Server-Port.
    /// </summary>
    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    /// <summary>
    /// Gibt an, ob SSL/TLS verwendet werden soll.
    /// </summary>
    public bool UseSsl { get; set; } = true;

    /// <summary>
    /// SMTP-Benutzername.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// SMTP-Passwort.
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Absender-E-Mail-Adresse.
    /// </summary>
    [EmailAddress]
    public string FromAddress { get; set; } = string.Empty;

    /// <summary>
    /// Absender-Name.
    /// </summary>
    public string FromName { get; set; } = "Breaker Tournament";

    /// <summary>
    /// Validiert die Konfiguration.
    /// </summary>
    public bool IsValid()
    {
        if (!Enabled)
            return true;

        return !string.IsNullOrWhiteSpace(Host) &&
               Port > 0 &&
               !string.IsNullOrWhiteSpace(Username) &&
               !string.IsNullOrWhiteSpace(Password) &&
               !string.IsNullOrWhiteSpace(FromAddress);
    }
}
