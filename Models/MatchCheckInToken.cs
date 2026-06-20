using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

/// <summary>
/// Repräsentiert ein sicheres Check-in-Token für Team-Captains.
/// Tokens werden nur als Hash gespeichert und niemals im Klartext geloggt.
/// </summary>
public class MatchCheckInToken
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int MatchId { get; set; }

    public Match? Match { get; set; }

    [Required]
    public int TeamId { get; set; }

    public Team? Team { get; set; }

    /// <summary>
    /// SHA-256 Hash des Original-Tokens.
    /// Das Original-Token wird niemals gespeichert.
    /// </summary>
    [Required]
    [MaxLength(64)] // SHA-256 hex string = 64 characters
    public string TokenHash { get; set; } = string.Empty;

    [Required]
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Zeitpunkt, zu dem das Token verwendet wurde.
    /// Null = noch nicht verwendet.
    /// </summary>
    public DateTime? UsedAt { get; set; }

    /// <summary>
    /// True, wenn das Token von einem Administrator widerrufen wurde.
    /// </summary>
    [Required]
    public bool IsRevoked { get; set; } = false;

    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
