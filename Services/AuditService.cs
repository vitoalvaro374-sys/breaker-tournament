using BreakerTournament.Data;
using BreakerTournament.Models;
using System.Security.Cryptography;
using System.Text;

namespace BreakerTournament.Services;

public interface IAuditService
{
    Task LogAsync(string action, string entity, int? entityId = null, string? details = null);
}

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditService(ApplicationDbContext context, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(string action, string entity, int? entityId = null, string? details = null)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var ipAddress = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
        
        // Sanitize details - entferne sensible Daten
        var sanitizedDetails = SanitizeDetails(details);

        var auditLog = new AuditLog
        {
            UserId = user?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
            UserName = user?.Identity?.Name ?? "Anonymous",
            UserRole = user?.IsInRole("Administrator") == true ? "Administrator" : 
                       user?.IsInRole("Moderator") == true ? "Moderator" : "User",
            Action = action,
            Entity = entity,
            EntityId = entityId,
            Details = sanitizedDetails,
            IpAddressHash = ipAddress != null ? HashIpAddress(ipAddress) : null,
            Timestamp = DateTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync();
    }
    
    private static string HashIpAddress(string ipAddress)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(ipAddress + "audit-salt");
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash).Substring(0, 16); // Gekürzt für Speicherplatz
    }
    
    private static string? SanitizeDetails(string? details)
    {
        if (string.IsNullOrWhiteSpace(details))
            return details;
            
        // Entferne potenzielle Tokens (32+ alphanumerische Zeichen)
        var sanitized = System.Text.RegularExpressions.Regex.Replace(
            details, 
            @"\b[a-zA-Z0-9]{32,}\b", 
            "[TOKEN_REMOVED]");
            
        // Entferne URLs mit token/webhook/password Parametern
        sanitized = System.Text.RegularExpressions.Regex.Replace(
            sanitized,
            @"(token|webhook|password|secret|key)=[^\s&]+",
            "$1=[REDACTED]",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            
        // Maskiere vollständige E-Mail-Adressen (behalte nur Domain)
        sanitized = System.Text.RegularExpressions.Regex.Replace(
            sanitized,
            @"\b([a-zA-Z0-9])[a-zA-Z0-9._%+-]*@([a-zA-Z0-9.-]+\.[a-zA-Z]{2,})\b",
            "$1***@$2");
            
        return sanitized;
    }
}
