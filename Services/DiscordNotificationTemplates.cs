using BreakerTournament.Models;

namespace BreakerTournament.Services;

/// <summary>
/// Statische Klasse für Discord-Benachrichtigungsvorlagen.
/// </summary>
public static class DiscordNotificationTemplates
{
    // Discord-Farben als Integer (Hex zu Dezimal)
    private const int ColorSuccess = 0x00FF00;  // Grün
    private const int ColorInfo = 0x3498DB;     // Blau
    private const int ColorWarning = 0xFFA500;  // Orange
    private const int ColorError = 0xFF0000;    // Rot
    private const int ColorPrimary = 0x667EEA;  // Lila (Breaker Tournament)

    #region Öffentliche Benachrichtigungen

    /// <summary>
    /// Öffentliche Benachrichtigung: Neues Team bestätigt.
    /// </summary>
    public static DiscordWebhookMessage TeamApproved(string teamName, string? tournamentName = null)
    {
        var embed = new DiscordEmbed
        {
            Title = "🎉 Neues Team zugelassen!",
            Description = $"**{teamName}** wurde für das Turnier zugelassen.",
            Color = ColorSuccess,
            Timestamp = DateTime.UtcNow,
            Footer = new DiscordEmbedFooter
            {
                Text = tournamentName ?? "Breaker Tournament"
            }
        };

        return new DiscordWebhookMessage
        {
            Username = "Breaker Tournament",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    /// <summary>
    /// Öffentliche Benachrichtigung: Match wurde angesetzt.
    /// </summary>
    public static DiscordWebhookMessage MatchScheduled(
        string team1Name,
        string team2Name,
        string round,
        DateTime matchTime,
        string? matchUrl = null,
        string? tournamentName = null)
    {
        var embed = new DiscordEmbed
        {
            Title = "🎮 Match angesetzt",
            Description = $"**{team1Name}** vs **{team2Name}**",
            Color = ColorPrimary,
            Url = matchUrl,
            Timestamp = DateTime.UtcNow,
            Fields = new List<DiscordEmbedField>
            {
                new() { Name = "Runde", Value = round, Inline = true },
                new() { Name = "Datum", Value = $"<t:{new DateTimeOffset(matchTime).ToUnixTimeSeconds()}:F>", Inline = true }
            },
            Footer = new DiscordEmbedFooter
            {
                Text = tournamentName ?? "Breaker Tournament"
            }
        };

        return new DiscordWebhookMessage
        {
            Username = "Breaker Tournament",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    /// <summary>
    /// Öffentliche Benachrichtigung: Match startet bald.
    /// </summary>
    public static DiscordWebhookMessage MatchStartingSoon(
        string team1Name,
        string team2Name,
        string round,
        DateTime matchTime,
        string? matchUrl = null)
    {
        var embed = new DiscordEmbed
        {
            Title = "⏰ Match startet bald!",
            Description = $"**{team1Name}** vs **{team2Name}**\n\nDas Match beginnt in Kürze!",
            Color = ColorWarning,
            Url = matchUrl,
            Timestamp = DateTime.UtcNow,
            Fields = new List<DiscordEmbedField>
            {
                new() { Name = "Runde", Value = round, Inline = true },
                new() { Name = "Match-Zeit", Value = $"<t:{new DateTimeOffset(matchTime).ToUnixTimeSeconds()}:R>", Inline = true }
            }
        };

        return new DiscordWebhookMessage
        {
            Username = "Breaker Tournament",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    /// <summary>
    /// Öffentliche Benachrichtigung: Beide Teams sind bereit.
    /// </summary>
    public static DiscordWebhookMessage BothTeamsReady(
        string team1Name,
        string team2Name,
        string round,
        string? matchUrl = null)
    {
        var embed = new DiscordEmbed
        {
            Title = "✅ Beide Teams bereit!",
            Description = $"**{team1Name}** und **{team2Name}** sind eingecheckt.\n\nDas Match kann beginnen!",
            Color = ColorSuccess,
            Url = matchUrl,
            Timestamp = DateTime.UtcNow,
            Fields = new List<DiscordEmbedField>
            {
                new() { Name = "Runde", Value = round, Inline = true }
            }
        };

        return new DiscordWebhookMessage
        {
            Username = "Breaker Tournament",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    /// <summary>
    /// Öffentliche Benachrichtigung: Match ist live.
    /// </summary>
    public static DiscordWebhookMessage MatchLive(
        string team1Name,
        string team2Name,
        string round,
        string? matchUrl = null)
    {
        var embed = new DiscordEmbed
        {
            Title = "🔴 LIVE: Match läuft!",
            Description = $"**{team1Name}** vs **{team2Name}**\n\nDas Match läuft jetzt!",
            Color = ColorError,
            Url = matchUrl,
            Timestamp = DateTime.UtcNow,
            Fields = new List<DiscordEmbedField>
            {
                new() { Name = "Runde", Value = round, Inline = true }
            }
        };

        return new DiscordWebhookMessage
        {
            Username = "Breaker Tournament",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    /// <summary>
    /// Öffentliche Benachrichtigung: Ergebnis veröffentlicht.
    /// </summary>
    public static DiscordWebhookMessage ResultPublished(
        string team1Name,
        string team2Name,
        int team1Score,
        int team2Score,
        string round,
        string? matchUrl = null)
    {
        var winnerName = team1Score > team2Score ? team1Name : team2Name;
        var loserName = team1Score > team2Score ? team2Name : team1Name;

        var embed = new DiscordEmbed
        {
            Title = "🏆 Match beendet!",
            Description = $"**{winnerName}** gewinnt gegen **{loserName}**!",
            Color = ColorSuccess,
            Url = matchUrl,
            Timestamp = DateTime.UtcNow,
            Fields = new List<DiscordEmbedField>
            {
                new() { Name = "Runde", Value = round, Inline = true },
                new() { Name = "Ergebnis", Value = $"**{team1Name}** {team1Score} - {team2Score} **{team2Name}**", Inline = false }
            }
        };

        return new DiscordWebhookMessage
        {
            Username = "Breaker Tournament",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    /// <summary>
    /// Öffentliche Benachrichtigung: Turniersieger steht fest.
    /// </summary>
    public static DiscordWebhookMessage TournamentWinner(
        string winnerTeamName,
        string? tournamentName = null,
        string? tournamentUrl = null)
    {
        var embed = new DiscordEmbed
        {
            Title = "👑 Turniersieger steht fest!",
            Description = $"Herzlichen Glückwunsch an **{winnerTeamName}**!\n\nSie haben das Turnier gewonnen! 🎉",
            Color = 0xFFD700, // Gold
            Url = tournamentUrl,
            Timestamp = DateTime.UtcNow,
            Footer = new DiscordEmbedFooter
            {
                Text = tournamentName ?? "Breaker Tournament"
            }
        };

        return new DiscordWebhookMessage
        {
            Content = "🏆🏆🏆",
            Username = "Breaker Tournament",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    #endregion

    #region Admin-Benachrichtigungen

    /// <summary>
    /// Admin-Benachrichtigung: Team wartet auf Freigabe.
    /// </summary>
    public static DiscordWebhookMessage TeamPendingApproval(
        string teamName,
        int pendingTeamsCount,
        string? adminUrl = null,
        string? mentionRoleId = null)
    {
        var content = !string.IsNullOrWhiteSpace(mentionRoleId)
            ? $"<@&{mentionRoleId}> Neues Team wartet auf Freigabe!"
            : null;

        var embed = new DiscordEmbed
        {
            Title = "📋 Team wartet auf Freigabe",
            Description = $"**{teamName}** hat sich registriert und wartet auf Freigabe.",
            Color = ColorInfo,
            Url = adminUrl,
            Timestamp = DateTime.UtcNow,
            Fields = new List<DiscordEmbedField>
            {
                new() { Name = "Wartende Teams", Value = pendingTeamsCount.ToString(), Inline = true }
            },
            Footer = new DiscordEmbedFooter
            {
                Text = "Admin-Aktion erforderlich"
            }
        };

        return new DiscordWebhookMessage
        {
            Content = content,
            Username = "Breaker Tournament Admin",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    /// <summary>
    /// Admin-Benachrichtigung: Team fehlt beim Check-in.
    /// </summary>
    public static DiscordWebhookMessage TeamMissingCheckIn(
        string teamName,
        string opponentName,
        string round,
        DateTime matchTime,
        string? adminUrl = null)
    {
        var embed = new DiscordEmbed
        {
            Title = "⚠️ Team fehlt beim Check-in",
            Description = $"**{teamName}** hat sich noch nicht eingecheckt!",
            Color = ColorWarning,
            Url = adminUrl,
            Timestamp = DateTime.UtcNow,
            Fields = new List<DiscordEmbedField>
            {
                new() { Name = "Gegner", Value = opponentName, Inline = true },
                new() { Name = "Runde", Value = round, Inline = true },
                new() { Name = "Match-Zeit", Value = $"<t:{new DateTimeOffset(matchTime).ToUnixTimeSeconds()}:F>", Inline = false }
            },
            Footer = new DiscordEmbedFooter
            {
                Text = "Mögliche Disqualifikation"
            }
        };

        return new DiscordWebhookMessage
        {
            Username = "Breaker Tournament Admin",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    /// <summary>
    /// Admin-Benachrichtigung: Verspäteter Check-in.
    /// </summary>
    public static DiscordWebhookMessage LateCheckIn(
        string teamName,
        string opponentName,
        string round,
        string? adminUrl = null)
    {
        var embed = new DiscordEmbed
        {
            Title = "🕐 Verspäteter Check-in",
            Description = $"**{teamName}** hat sich verspätet eingecheckt.",
            Color = ColorWarning,
            Url = adminUrl,
            Timestamp = DateTime.UtcNow,
            Fields = new List<DiscordEmbedField>
            {
                new() { Name = "Gegner", Value = opponentName, Inline = true },
                new() { Name = "Runde", Value = round, Inline = true }
            },
            Footer = new DiscordEmbedFooter
            {
                Text = "Zur Information"
            }
        };

        return new DiscordWebhookMessage
        {
            Username = "Breaker Tournament Admin",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    /// <summary>
    /// Admin-Benachrichtigung: Match benötigt manuelle Prüfung.
    /// </summary>
    public static DiscordWebhookMessage MatchRequiresReview(
        string team1Name,
        string team2Name,
        string round,
        string reason,
        string? adminUrl = null,
        string? mentionRoleId = null)
    {
        var content = !string.IsNullOrWhiteSpace(mentionRoleId)
            ? $"<@&{mentionRoleId}> Match benötigt Prüfung!"
            : null;

        var embed = new DiscordEmbed
        {
            Title = "🔍 Match benötigt manuelle Prüfung",
            Description = $"**{team1Name}** vs **{team2Name}**",
            Color = ColorError,
            Url = adminUrl,
            Timestamp = DateTime.UtcNow,
            Fields = new List<DiscordEmbedField>
            {
                new() { Name = "Runde", Value = round, Inline = true },
                new() { Name = "Grund", Value = reason, Inline = false }
            },
            Footer = new DiscordEmbedFooter
            {
                Text = "Admin-Aktion erforderlich"
            }
        };

        return new DiscordWebhookMessage
        {
            Content = content,
            Username = "Breaker Tournament Admin",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    /// <summary>
    /// Admin-Benachrichtigung: Benachrichtigung fehlgeschlagen.
    /// </summary>
    public static DiscordWebhookMessage NotificationFailed(
        string notificationType,
        string targetDescription,
        string errorSummary)
    {
        var embed = new DiscordEmbed
        {
            Title = "⚠️ Benachrichtigung fehlgeschlagen",
            Description = $"Eine {notificationType}-Benachrichtigung konnte nicht gesendet werden.",
            Color = ColorWarning,
            Timestamp = DateTime.UtcNow,
            Fields = new List<DiscordEmbedField>
            {
                new() { Name = "Ziel", Value = targetDescription, Inline = false },
                new() { Name = "Fehler", Value = errorSummary.Length > 1024 ? errorSummary.Substring(0, 1021) + "..." : errorSummary, Inline = false }
            },
            Footer = new DiscordEmbedFooter
            {
                Text = "Zur Information"
            }
        };

        return new DiscordWebhookMessage
        {
            Username = "Breaker Tournament Admin",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    /// <summary>
    /// Admin-Benachrichtigung: Kritische Adminaktion ausgeführt.
    /// </summary>
    public static DiscordWebhookMessage CriticalAdminAction(
        string action,
        string performedBy,
        string details,
        string? mentionRoleId = null)
    {
        var content = !string.IsNullOrWhiteSpace(mentionRoleId)
            ? $"<@&{mentionRoleId}> Kritische Admin-Aktion!"
            : null;

        var embed = new DiscordEmbed
        {
            Title = "🚨 Kritische Admin-Aktion",
            Description = $"**{action}** wurde ausgeführt.",
            Color = ColorError,
            Timestamp = DateTime.UtcNow,
            Fields = new List<DiscordEmbedField>
            {
                new() { Name = "Ausgeführt von", Value = performedBy, Inline = true },
                new() { Name = "Details", Value = details.Length > 1024 ? details.Substring(0, 1021) + "..." : details, Inline = false }
            },
            Footer = new DiscordEmbedFooter
            {
                Text = "Audit-Log prüfen"
            }
        };

        return new DiscordWebhookMessage
        {
            Content = content,
            Username = "Breaker Tournament Admin",
            Embeds = new List<DiscordEmbed> { embed }
        };
    }

    #endregion
}
