using BreakerTournament.Models;
using BreakerTournament.Services;
using Xunit;

namespace BreakerTournament.Tests.Discord;

public class DiscordNotificationTemplatesTests
{
    [Fact]
    public void TeamApproved_CreatesValidMessage()
    {
        // Act
        var message = DiscordNotificationTemplates.TeamApproved("Test Team");

        // Assert
        Assert.NotNull(message);
        Assert.NotNull(message.Embeds);
        Assert.Single(message.Embeds);
        Assert.Contains("Test Team", message.Embeds[0].Description);
        Assert.Contains("zugelassen", message.Embeds[0].Title);
    }

    [Fact]
    public void MatchScheduled_CreatesValidMessage()
    {
        // Arrange
        var matchTime = new DateTime(2026, 6, 20, 18, 0, 0, DateTimeKind.Utc);

        // Act
        var message = DiscordNotificationTemplates.MatchScheduled(
            "Team A",
            "Team B",
            "Viertelfinale",
            matchTime);

        // Assert
        Assert.NotNull(message.Embeds);
        Assert.Single(message.Embeds);
        var embed = message.Embeds[0];
        Assert.Contains("Team A", embed.Description);
        Assert.Contains("Team B", embed.Description);
        Assert.Contains("Viertelfinale", embed.Fields![0].Value);
    }

    [Fact]
    public void BothTeamsReady_CreatesValidMessage()
    {
        // Act
        var message = DiscordNotificationTemplates.BothTeamsReady(
            "Team A",
            "Team B",
            "Finale");

        // Assert
        Assert.NotNull(message.Embeds);
        var embed = message.Embeds[0];
        Assert.Contains("bereit", embed.Title);
        Assert.Contains("Team A", embed.Description);
        Assert.Contains("Team B", embed.Description);
    }

    [Fact]
    public void ResultPublished_CreatesValidMessage()
    {
        // Act
        var message = DiscordNotificationTemplates.ResultPublished(
            "Team A",
            "Team B",
            2,
            1,
            "Finale");

        // Assert
        Assert.NotNull(message.Embeds);
        var embed = message.Embeds[0];
        Assert.Contains("Team A", embed.Description); // Gewinner
        Assert.Contains("2", embed.Fields![1].Value);
        Assert.Contains("1", embed.Fields[1].Value);
    }

    [Fact]
    public void TournamentWinner_CreatesValidMessage()
    {
        // Act
        var message = DiscordNotificationTemplates.TournamentWinner("Champions");

        // Assert
        Assert.NotNull(message.Embeds);
        var embed = message.Embeds[0];
        Assert.Contains("Champions", embed.Description);
        Assert.Contains("Turniersieger", embed.Title);
        Assert.NotNull(message.Content); // Hat auch Content
    }

    [Fact]
    public void TeamPendingApproval_CreatesAdminMessage()
    {
        // Act
        var message = DiscordNotificationTemplates.TeamPendingApproval(
            "Test Team",
            5);

        // Assert
        Assert.NotNull(message.Embeds);
        Assert.Equal("Breaker Tournament Admin", message.Username);
        var embed = message.Embeds[0];
        Assert.Contains("Test Team", embed.Description);
        Assert.Equal("5", embed.Fields![0].Value);
    }

    [Fact]
    public void TeamPendingApproval_WithMentionRole_MentionsRole()
    {
        // Act
        var message = DiscordNotificationTemplates.TeamPendingApproval(
            "Test Team",
            5,
            mentionRoleId: "123456789");

        // Assert
        Assert.NotNull(message.Content);
        Assert.Contains("<@&123456789>", message.Content);
    }

    [Fact]
    public void TeamMissingCheckIn_CreatesWarningMessage()
    {
        // Arrange
        var matchTime = DateTime.UtcNow.AddHours(1);

        // Act
        var message = DiscordNotificationTemplates.TeamMissingCheckIn(
            "Team A",
            "Team B",
            "Finale",
            matchTime);

        // Assert
        Assert.NotNull(message.Embeds);
        var embed = message.Embeds[0];
        Assert.Contains("Team A", embed.Description);
        Assert.Contains("Team B", embed.Fields![0].Value);
    }

    [Fact]
    public void LateCheckIn_CreatesValidMessage()
    {
        // Act
        var message = DiscordNotificationTemplates.LateCheckIn(
            "Team A",
            "Team B",
            "Halbfinale");

        // Assert
        Assert.NotNull(message.Embeds);
        var embed = message.Embeds[0];
        Assert.Contains("verspätet", embed.Title, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Team A", embed.Description);
    }

    [Fact]
    public void MatchRequiresReview_CreatesValidMessage()
    {
        // Act
        var message = DiscordNotificationTemplates.MatchRequiresReview(
            "Team A",
            "Team B",
            "Finale",
            "Beide Teams verspätet");

        // Assert
        Assert.NotNull(message.Embeds);
        var embed = message.Embeds[0];
        Assert.Contains("Prüfung", embed.Title);
        Assert.Contains("Team A", embed.Description);
        Assert.Contains("Team B", embed.Description);
        Assert.Contains("verspätet", embed.Fields![1].Value);
    }

    [Fact]
    public void MatchRequiresReview_WithMentionRole_MentionsRole()
    {
        // Act
        var message = DiscordNotificationTemplates.MatchRequiresReview(
            "Team A",
            "Team B",
            "Finale",
            "Problem",
            mentionRoleId: "987654321");

        // Assert
        Assert.NotNull(message.Content);
        Assert.Contains("<@&987654321>", message.Content);
    }

    [Fact]
    public void NotificationFailed_CreatesValidMessage()
    {
        // Act
        var message = DiscordNotificationTemplates.NotificationFailed(
            "E-Mail",
            "captain@example.com",
            "SMTP-Verbindung fehlgeschlagen");

        // Assert
        Assert.NotNull(message.Embeds);
        var embed = message.Embeds[0];
        Assert.Contains("fehlgeschlagen", embed.Title);
        Assert.Contains("E-Mail", embed.Description);
    }

    [Fact]
    public void CriticalAdminAction_CreatesValidMessage()
    {
        // Act
        var message = DiscordNotificationTemplates.CriticalAdminAction(
            "Default Win vergeben",
            "Admin User",
            "Team A wegen NoShow");

        // Assert
        Assert.NotNull(message.Embeds);
        var embed = message.Embeds[0];
        Assert.Contains("Kritische", embed.Title);
        Assert.Contains("Default Win", embed.Description);
        Assert.Contains("Admin User", embed.Fields![0].Value);
    }

    [Fact]
    public void AllPublicTemplates_HaveEmbeds()
    {
        // Arrange
        var matchTime = DateTime.UtcNow.AddHours(1);

        var templates = new List<DiscordWebhookMessage>
        {
            DiscordNotificationTemplates.TeamApproved("Team"),
            DiscordNotificationTemplates.MatchScheduled("A", "B", "R1", matchTime),
            DiscordNotificationTemplates.MatchStartingSoon("A", "B", "R1", matchTime),
            DiscordNotificationTemplates.BothTeamsReady("A", "B", "R1"),
            DiscordNotificationTemplates.MatchLive("A", "B", "R1"),
            DiscordNotificationTemplates.ResultPublished("A", "B", 2, 1, "R1"),
            DiscordNotificationTemplates.TournamentWinner("Winner")
        };

        // Assert
        foreach (var template in templates)
        {
            Assert.NotNull(template.Embeds);
            Assert.NotEmpty(template.Embeds);
            Assert.NotNull(template.Embeds[0].Title);
            Assert.NotNull(template.Embeds[0].Timestamp);
        }
    }

    [Fact]
    public void AllAdminTemplates_HaveCorrectUsername()
    {
        // Arrange
        var matchTime = DateTime.UtcNow.AddHours(1);

        var templates = new List<DiscordWebhookMessage>
        {
            DiscordNotificationTemplates.TeamPendingApproval("Team", 1),
            DiscordNotificationTemplates.TeamMissingCheckIn("A", "B", "R1", matchTime),
            DiscordNotificationTemplates.LateCheckIn("A", "B", "R1"),
            DiscordNotificationTemplates.MatchRequiresReview("A", "B", "R1", "Reason"),
            DiscordNotificationTemplates.NotificationFailed("Type", "Target", "Error"),
            DiscordNotificationTemplates.CriticalAdminAction("Action", "User", "Details")
        };

        // Assert
        foreach (var template in templates)
        {
            Assert.Equal("Breaker Tournament Admin", template.Username);
        }
    }

    [Fact]
    public void AllTemplates_HaveColors()
    {
        // Arrange
        var matchTime = DateTime.UtcNow.AddHours(1);

        var templates = new List<DiscordWebhookMessage>
        {
            DiscordNotificationTemplates.TeamApproved("Team"),
            DiscordNotificationTemplates.MatchScheduled("A", "B", "R1", matchTime),
            DiscordNotificationTemplates.TeamPendingApproval("Team", 1),
            DiscordNotificationTemplates.TeamMissingCheckIn("A", "B", "R1", matchTime)
        };

        // Assert
        foreach (var template in templates)
        {
            Assert.NotNull(template.Embeds);
            Assert.NotNull(template.Embeds[0].Color);
            Assert.True(template.Embeds[0].Color > 0);
        }
    }

    [Fact]
    public void MatchScheduled_WithUrl_SetsEmbedUrl()
    {
        // Act
        var message = DiscordNotificationTemplates.MatchScheduled(
            "A", "B", "R1",
            DateTime.UtcNow,
            matchUrl: "https://tournament.example.com/match/123");

        // Assert
        Assert.Equal("https://tournament.example.com/match/123", message.Embeds![0].Url);
    }

    [Fact]
    public void AllTemplates_UseTimestamps()
    {
        // Act
        var before = DateTime.UtcNow.AddSeconds(-1);
        var message = DiscordNotificationTemplates.TeamApproved("Team");
        var after = DateTime.UtcNow.AddSeconds(1);

        // Assert
        Assert.NotNull(message.Embeds);
        Assert.NotNull(message.Embeds[0].Timestamp);
        Assert.True(message.Embeds[0].Timestamp >= before);
        Assert.True(message.Embeds[0].Timestamp <= after);
    }
}
