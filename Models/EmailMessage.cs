using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

/// <summary>
/// Repräsentiert eine E-Mail-Nachricht.
/// </summary>
public class EmailMessage
{
    /// <summary>
    /// E-Mail-Adresse des Empfängers.
    /// </summary>
    [Required]
    [EmailAddress]
    public string To { get; set; } = string.Empty;

    /// <summary>
    /// Name des Empfängers (optional).
    /// </summary>
    public string? ToName { get; set; }

    /// <summary>
    /// Betreff der E-Mail.
    /// </summary>
    [Required]
    [StringLength(500)]
    public string Subject { get; set; } = string.Empty;

    /// <summary>
    /// HTML-Inhalt der E-Mail.
    /// </summary>
    public string? HtmlBody { get; set; }

    /// <summary>
    /// Klartext-Inhalt der E-Mail (Fallback).
    /// </summary>
    public string? TextBody { get; set; }

    /// <summary>
    /// ReplyTo-Adresse (optional).
    /// </summary>
    [EmailAddress]
    public string? ReplyTo { get; set; }

    /// <summary>
    /// ReplyTo-Name (optional).
    /// </summary>
    public string? ReplyToName { get; set; }

    /// <summary>
    /// Gibt an, ob mindestens ein Body vorhanden ist.
    /// </summary>
    public bool HasBody => !string.IsNullOrWhiteSpace(HtmlBody) || !string.IsNullOrWhiteSpace(TextBody);
}
