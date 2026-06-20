using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

/// <summary>
/// Protokoll für versendete Benachrichtigungen.
/// Verhindert Duplikate und ermöglicht Fehlerbehandlung.
/// </summary>
public class NotificationLog
{
    /// <summary>
    /// Eindeutige ID
    /// </summary>
    public int Id { get; set; }
    
    /// <summary>
    /// Art der Benachrichtigung
    /// </summary>
    public NotificationType NotificationType { get; set; }
    
    /// <summary>
    /// Versandkanal
    /// </summary>
    public NotificationChannel Channel { get; set; }
    
    /// <summary>
    /// Empfänger (maskiert bei E-Mail-Adressen)
    /// </summary>
    [Required]
    [MaxLength(500)]
    public string Recipient { get; set; } = string.Empty;
    
    /// <summary>
    /// Typ der zugehörigen Entität
    /// </summary>
    public RelatedEntityType RelatedEntityType { get; set; }
    
    /// <summary>
    /// ID der zugehörigen Entität (z.B. TeamId, MatchId)
    /// </summary>
    public int? RelatedEntityId { get; set; }
    
    /// <summary>
    /// Zeitpunkt des erfolgreichen Versands (null = noch nicht versendet)
    /// </summary>
    public DateTime? SentAt { get; set; }
    
    /// <summary>
    /// Erfolgreich versendet
    /// </summary>
    public bool Success { get; set; }
    
    /// <summary>
    /// Fehlermeldung (ohne Secrets oder Tokens)
    /// </summary>
    [MaxLength(2000)]
    public string? ErrorMessage { get; set; }
    
    /// <summary>
    /// Deduplizierungsschlüssel (verhindert doppelte Benachrichtigungen)
    /// Format: {NotificationType}_{Channel}_{Recipient}_{RelatedEntityType}_{RelatedEntityId}
    /// </summary>
    [Required]
    [MaxLength(500)]
    public string DeduplicationKey { get; set; } = string.Empty;
    
    /// <summary>
    /// Anzahl der Wiederholungsversuche
    /// </summary>
    public int RetryCount { get; set; }
    
    /// <summary>
    /// Erstellungszeitpunkt
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
