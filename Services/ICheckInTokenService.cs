using BreakerTournament.Models;

namespace BreakerTournament.Services;

/// <summary>
/// Service für sichere Token-basierte Check-ins.
/// WICHTIG: Tokens werden niemals im Klartext gespeichert oder geloggt.
/// </summary>
public interface ICheckInTokenService
{
    /// <summary>
    /// Erzeugt ein neues Token für ein Match und Team.
    /// Widerruft automatisch alle alten aktiven Tokens für dieses Match/Team.
    /// </summary>
    /// <returns>Tuple mit (Token im Klartext (nur einmalig!), TokenEntity)</returns>
    Task<(string PlainToken, MatchCheckInToken TokenEntity)> GenerateTokenAsync(
        int matchId, 
        int teamId, 
        DateTime expiresAt,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validiert ein Token und gibt die zugehörigen Match- und Team-Daten zurück.
    /// </summary>
    /// <returns>Tuple mit (IsValid, ErrorMessage, MatchCheckInToken?, Match?, Team?)</returns>
    Task<(bool IsValid, string? ErrorMessage, MatchCheckInToken? Token, Match? Match, Team? Team)> 
        ValidateTokenAsync(string plainToken, CancellationToken cancellationToken = default);

    /// <summary>
    /// Markiert ein Token als verwendet.
    /// Muss in einer Transaktion mit dem Check-in erfolgen.
    /// </summary>
    Task MarkTokenAsUsedAsync(int tokenId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Widerruft ein Token.
    /// </summary>
    Task RevokeTokenAsync(int tokenId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Erneuert ein Token (widerruft altes und erstellt neues).
    /// </summary>
    /// <returns>Tuple mit (Neues Token im Klartext, TokenEntity)</returns>
    Task<(string PlainToken, MatchCheckInToken TokenEntity)> RenewTokenAsync(
        int matchId,
        int teamId,
        DateTime expiresAt,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Prüft, ob ein aktives Token für Match und Team existiert.
    /// </summary>
    Task<MatchCheckInToken?> GetActiveTokenAsync(
        int matchId,
        int teamId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Erstellt einen SHA-256 Hash eines Tokens.
    /// WICHTIG: Diese Methode ist public für Test-Zwecke, sollte aber niemals mit echten Tokens in Logs verwendet werden.
    /// </summary>
    string HashToken(string plainToken);
}
