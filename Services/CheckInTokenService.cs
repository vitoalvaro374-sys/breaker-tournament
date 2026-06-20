using System.Security.Cryptography;
using System.Text;
using BreakerTournament.Data;
using BreakerTournament.Models;
using Microsoft.EntityFrameworkCore;

namespace BreakerTournament.Services;

/// <summary>
/// Service für sichere Token-basierte Check-ins.
/// Verwendet kryptografisch sichere Token-Generierung und speichert nur SHA-256 Hashes.
/// </summary>
public class CheckInTokenService : ICheckInTokenService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CheckInTokenService> _logger;
    
    // Token-Länge in Bytes (32 Bytes = 256 Bit Entropie)
    private const int TOKEN_LENGTH_BYTES = 32;

    public CheckInTokenService(
        ApplicationDbContext context,
        ILogger<CheckInTokenService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<(string PlainToken, MatchCheckInToken TokenEntity)> GenerateTokenAsync(
        int matchId,
        int teamId,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        // Validierung
        var match = await _context.Matches.FindAsync(new object[] { matchId }, cancellationToken);
        if (match == null)
        {
            throw new ArgumentException("Match nicht gefunden.", nameof(matchId));
        }

        var team = await _context.Teams.FindAsync(new object[] { teamId }, cancellationToken);
        if (team == null)
        {
            throw new ArgumentException("Team nicht gefunden.", nameof(teamId));
        }

        // Widerrufe alle alten aktiven Tokens für dieses Match/Team
        await RevokeAllActiveTokensAsync(matchId, teamId, cancellationToken);

        // Erzeuge kryptografisch sicheres Token
        var plainToken = GenerateSecureToken();
        var tokenHash = HashToken(plainToken);

        var tokenEntity = new MatchCheckInToken
        {
            MatchId = matchId,
            TeamId = teamId,
            TokenHash = tokenHash,
            ExpiresAt = expiresAt,
            CreatedAt = DateTime.UtcNow,
            IsRevoked = false,
            UsedAt = null
        };

        _context.MatchCheckInTokens.Add(tokenEntity);
        await _context.SaveChangesAsync(cancellationToken);

        // WICHTIG: Token wird nur einmal zurückgegeben, niemals geloggt
        _logger.LogInformation(
            "Token für Match {MatchId} und Team {TeamId} erzeugt. Expires: {ExpiresAt}. " +
            "ACHTUNG: Token wird NICHT geloggt aus Sicherheitsgründen.",
            matchId, teamId, expiresAt);

        return (plainToken, tokenEntity);
    }

    public async Task<(bool IsValid, string? ErrorMessage, MatchCheckInToken? Token, Match? Match, Team? Team)> 
        ValidateTokenAsync(string plainToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(plainToken))
        {
            return (false, "Token ist ungültig.", null, null, null);
        }

        var tokenHash = HashToken(plainToken);

        var token = await _context.MatchCheckInTokens
            .Include(t => t.Match)
                .ThenInclude(m => m!.Tournament)
            .Include(t => t.Match)
                .ThenInclude(m => m!.Team1)
            .Include(t => t.Match)
                .ThenInclude(m => m!.Team2)
            .Include(t => t.Team)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (token == null)
        {
            _logger.LogWarning("Token-Validierung fehlgeschlagen: Token nicht gefunden.");
            return (false, "Token ist ungültig.", null, null, null);
        }

        // Prüfe, ob Token widerrufen wurde
        if (token.IsRevoked)
        {
            _logger.LogWarning(
                "Token-Validierung fehlgeschlagen: Token {TokenId} wurde widerrufen.",
                token.Id);
            return (false, "Dieses Token wurde widerrufen.", token, null, null);
        }

        // Prüfe, ob Token bereits verwendet wurde
        if (token.UsedAt.HasValue)
        {
            _logger.LogWarning(
                "Token-Validierung fehlgeschlagen: Token {TokenId} wurde bereits verwendet am {UsedAt}.",
                token.Id, token.UsedAt);
            return (false, "Dieses Token wurde bereits verwendet.", token, null, null);
        }

        // Prüfe, ob Token abgelaufen ist
        if (token.ExpiresAt < DateTime.UtcNow)
        {
            _logger.LogWarning(
                "Token-Validierung fehlgeschlagen: Token {TokenId} ist abgelaufen am {ExpiresAt}.",
                token.Id, token.ExpiresAt);
            return (false, "Dieses Token ist abgelaufen.", token, null, null);
        }

        _logger.LogInformation(
            "Token {TokenId} erfolgreich validiert für Match {MatchId} und Team {TeamId}.",
            token.Id, token.MatchId, token.TeamId);

        return (true, null, token, token.Match, token.Team);
    }

    public async Task MarkTokenAsUsedAsync(int tokenId, CancellationToken cancellationToken = default)
    {
        var token = await _context.MatchCheckInTokens.FindAsync(new object[] { tokenId }, cancellationToken);
        if (token == null)
        {
            throw new ArgumentException("Token nicht gefunden.", nameof(tokenId));
        }

        if (token.UsedAt.HasValue)
        {
            throw new InvalidOperationException("Token wurde bereits verwendet.");
        }

        token.UsedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Token {TokenId} als verwendet markiert für Match {MatchId} und Team {TeamId}.",
            tokenId, token.MatchId, token.TeamId);
    }

    public async Task RevokeTokenAsync(int tokenId, CancellationToken cancellationToken = default)
    {
        var token = await _context.MatchCheckInTokens.FindAsync(new object[] { tokenId }, cancellationToken);
        if (token == null)
        {
            throw new ArgumentException("Token nicht gefunden.", nameof(tokenId));
        }

        token.IsRevoked = true;
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Token {TokenId} widerrufen für Match {MatchId} und Team {TeamId}.",
            tokenId, token.MatchId, token.TeamId);
    }

    public async Task<(string PlainToken, MatchCheckInToken TokenEntity)> RenewTokenAsync(
        int matchId,
        int teamId,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        // Widerrufe alle alten Tokens und erzeuge neues
        return await GenerateTokenAsync(matchId, teamId, expiresAt, cancellationToken);
    }

    public async Task<MatchCheckInToken?> GetActiveTokenAsync(
        int matchId,
        int teamId,
        CancellationToken cancellationToken = default)
    {
        return await _context.MatchCheckInTokens
            .Where(t => t.MatchId == matchId 
                && t.TeamId == teamId 
                && !t.IsRevoked 
                && !t.UsedAt.HasValue 
                && t.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public string HashToken(string plainToken)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(plainToken);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash);
    }

    /// <summary>
    /// Erzeugt ein kryptografisch sicheres Token mit 256 Bit Entropie.
    /// </summary>
    private string GenerateSecureToken()
    {
        var bytes = new byte[TOKEN_LENGTH_BYTES];
        RandomNumberGenerator.Fill(bytes);
        // Verwende Base64URL für URL-sichere Tokens
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    /// <summary>
    /// Widerruft alle aktiven Tokens für ein Match/Team.
    /// </summary>
    private async Task RevokeAllActiveTokensAsync(
        int matchId,
        int teamId,
        CancellationToken cancellationToken)
    {
        var activeTokens = await _context.MatchCheckInTokens
            .Where(t => t.MatchId == matchId 
                && t.TeamId == teamId 
                && !t.IsRevoked 
                && !t.UsedAt.HasValue)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.IsRevoked = true;
        }

        if (activeTokens.Any())
        {
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(
                "{Count} alte Token(s) für Match {MatchId} und Team {TeamId} widerrufen.",
                activeTokens.Count, matchId, teamId);
        }
    }
}
