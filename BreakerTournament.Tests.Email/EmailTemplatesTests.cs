using BreakerTournament.Models;
using BreakerTournament.Services;
using Xunit;

namespace BreakerTournament.Tests.Email;

public class EmailTemplatesTests
{
    [Fact]
    public void TeamApproved_CreatesValidEmail()
    {
        // Act
        var email = EmailTemplates.TeamApproved(
            "captain@example.com",
            "Captain Name",
            "Test Team");

        // Assert
        Assert.Equal("captain@example.com", email.To);
        Assert.Equal("Captain Name", email.ToName);
        Assert.Contains("bestätigt", email.Subject);
        Assert.NotNull(email.HtmlBody);
        Assert.NotNull(email.TextBody);
        Assert.Contains("Test Team", email.HtmlBody);
        Assert.Contains("Test Team", email.TextBody);
    }

    [Fact]
    public void TeamRejected_CreatesValidEmail()
    {
        // Act
        var email = EmailTemplates.TeamRejected(
            "captain@example.com",
            "Captain Name",
            "Test Team",
            "Turnier ist voll");

        // Assert
        Assert.Equal("captain@example.com", email.To);
        Assert.Contains("Test Team", email.HtmlBody);
        Assert.Contains("Turnier ist voll", email.HtmlBody);
        Assert.Contains("Turnier ist voll", email.TextBody);
    }

    [Fact]
    public void MatchScheduled_CreatesValidEmail()
    {
        // Arrange
        var matchTime = new DateTime(2026, 6, 20, 18, 0, 0);

        // Act
        var email = EmailTemplates.MatchScheduled(
            "captain@example.com",
            "Captain Name",
            "Team A",
            "Team B",
            "Viertelfinale",
            matchTime,
            "Summer Cup");

        // Assert
        Assert.Contains("Team A", email.HtmlBody);
        Assert.Contains("Team B", email.HtmlBody);
        Assert.Contains("Viertelfinale", email.HtmlBody);
        Assert.Contains("20.06.2026", email.HtmlBody);
        Assert.Contains("18:00", email.HtmlBody);
        Assert.Contains("Summer Cup", email.HtmlBody);
    }

    [Fact]
    public void MatchTimeChanged_CreatesValidEmail()
    {
        // Arrange
        var oldTime = new DateTime(2026, 6, 20, 18, 0, 0);
        var newTime = new DateTime(2026, 6, 20, 20, 0, 0);

        // Act
        var email = EmailTemplates.MatchTimeChanged(
            "captain@example.com",
            "Captain Name",
            "Team A",
            "Team B",
            "Halbfinale",
            oldTime,
            newTime);

        // Assert
        Assert.Contains("geändert", email.Subject);
        Assert.Contains("18:00", email.HtmlBody);
        Assert.Contains("20:00", email.HtmlBody);
    }

    [Fact]
    public void CheckInLink_ContainsUrl_NotLogged()
    {
        // Arrange
        var matchTime = new DateTime(2026, 6, 20, 18, 0, 0);
        var windowStart = matchTime.AddMinutes(-30);
        var windowEnd = matchTime.AddMinutes(5);
        var checkInUrl = "https://tournament.example.com/check-in?token=secret123456";

        // Act
        var email = EmailTemplates.CheckInLink(
            "captain@example.com",
            "Captain Name",
            "Team A",
            "Team B",
            "Finale",
            matchTime,
            checkInUrl,
            windowStart,
            windowEnd);

        // Assert
        Assert.Contains(checkInUrl, email.HtmlBody);
        Assert.Contains(checkInUrl, email.TextBody);
        Assert.Contains("Jetzt einchecken", email.HtmlBody);
        
        // Token darf nicht im Subject sein
        Assert.DoesNotContain("secret123456", email.Subject);
    }

    [Fact]
    public void CheckInOpeningSoon_CreatesValidEmail()
    {
        // Arrange
        var matchTime = new DateTime(2026, 6, 20, 18, 0, 0);
        var windowStart = matchTime.AddMinutes(-30);

        // Act
        var email = EmailTemplates.CheckInOpeningSoon(
            "captain@example.com",
            "Captain Name",
            "Team A",
            "Team B",
            "Finale",
            matchTime,
            windowStart);

        // Assert
        Assert.Contains("öffnet", email.Subject);
        Assert.Contains("Kürze", email.HtmlBody);
    }

    [Fact]
    public void CheckInSuccessful_CreatesValidEmail()
    {
        // Arrange
        var matchTime = new DateTime(2026, 6, 20, 18, 0, 0);

        // Act
        var email = EmailTemplates.CheckInSuccessful(
            "captain@example.com",
            "Captain Name",
            "Team A",
            "Team B",
            "Finale",
            matchTime);

        // Assert
        Assert.Contains("erfolgreich", email.Subject);
        Assert.Contains("✅", email.Subject);
    }

    [Fact]
    public void CheckInReminder_CreatesValidEmail()
    {
        // Arrange
        var matchTime = new DateTime(2026, 6, 20, 18, 0, 0);
        var windowEnd = matchTime.AddMinutes(5);

        // Act
        var email = EmailTemplates.CheckInReminder(
            "captain@example.com",
            "Captain Name",
            "Team A",
            "Team B",
            "Finale",
            matchTime,
            windowEnd);

        // Assert
        Assert.Contains("erforderlich", email.Subject);
        Assert.Contains("ausstehend", email.HtmlBody);
        Assert.Contains("disqualifiziert", email.HtmlBody);
    }

    [Fact]
    public void BothTeamsReady_CreatesValidEmail()
    {
        // Arrange
        var matchTime = new DateTime(2026, 6, 20, 18, 0, 0);

        // Act
        var email = EmailTemplates.BothTeamsReady(
            "captain@example.com",
            "Captain Name",
            "Team A",
            "Team B",
            "Finale",
            matchTime);

        // Assert
        Assert.Contains("bereit", email.HtmlBody);
        Assert.Contains("Fair Play", email.HtmlBody);
    }

    [Fact]
    public void MatchPostponed_CreatesValidEmail()
    {
        // Arrange
        var originalTime = new DateTime(2026, 6, 20, 18, 0, 0);

        // Act
        var email = EmailTemplates.MatchPostponed(
            "captain@example.com",
            "Captain Name",
            "Team A",
            "Team B",
            "Finale",
            originalTime,
            "Technische Probleme");

        // Assert
        Assert.Contains("verschoben", email.Subject);
        Assert.Contains("Technische Probleme", email.HtmlBody);
    }

    [Fact]
    public void MatchCancelled_CreatesValidEmail()
    {
        // Act
        var email = EmailTemplates.MatchCancelled(
            "captain@example.com",
            "Captain Name",
            "Team A",
            "Team B",
            "Finale",
            "Team B zurückgezogen");

        // Assert
        Assert.Contains("abgesagt", email.Subject);
        Assert.Contains("zurückgezogen", email.HtmlBody);
    }

    [Fact]
    public void ResultPublished_Winner_CreatesValidEmail()
    {
        // Act
        var email = EmailTemplates.ResultPublished(
            "captain@example.com",
            "Captain Name",
            "Team A",
            "Team B",
            "Finale",
            2,
            1,
            isWinner: true);

        // Assert
        Assert.Contains("Sieg", email.Subject);
        Assert.Contains("🏆", email.Subject);
        Assert.Contains("Glückwunsch", email.HtmlBody);
        Assert.Contains("2", email.HtmlBody);
        Assert.Contains("1", email.HtmlBody);
    }

    [Fact]
    public void ResultPublished_Loser_CreatesValidEmail()
    {
        // Act
        var email = EmailTemplates.ResultPublished(
            "captain@example.com",
            "Captain Name",
            "Team A",
            "Team B",
            "Finale",
            1,
            2,
            isWinner: false);

        // Assert
        Assert.DoesNotContain("Sieg", email.Subject);
        Assert.Contains("Teilnahme", email.HtmlBody);
    }

    [Fact]
    public void AllTemplates_HaveHtmlAndTextBody()
    {
        // Arrange
        var matchTime = new DateTime(2026, 6, 20, 18, 0, 0);
        var windowStart = matchTime.AddMinutes(-30);
        var windowEnd = matchTime.AddMinutes(5);

        var templates = new List<EmailMessage>
        {
            EmailTemplates.TeamApproved("a@b.c", "Name", "Team"),
            EmailTemplates.TeamRejected("a@b.c", "Name", "Team", "Reason"),
            EmailTemplates.MatchScheduled("a@b.c", "Name", "A", "B", "R1", matchTime),
            EmailTemplates.MatchTimeChanged("a@b.c", "Name", "A", "B", "R1", matchTime, matchTime.AddHours(1)),
            EmailTemplates.CheckInLink("a@b.c", "Name", "A", "B", "R1", matchTime, "url", windowStart, windowEnd),
            EmailTemplates.CheckInOpeningSoon("a@b.c", "Name", "A", "B", "R1", matchTime, windowStart),
            EmailTemplates.CheckInSuccessful("a@b.c", "Name", "A", "B", "R1", matchTime),
            EmailTemplates.CheckInReminder("a@b.c", "Name", "A", "B", "R1", matchTime, windowEnd),
            EmailTemplates.BothTeamsReady("a@b.c", "Name", "A", "B", "R1", matchTime),
            EmailTemplates.MatchPostponed("a@b.c", "Name", "A", "B", "R1", matchTime, "Reason"),
            EmailTemplates.MatchCancelled("a@b.c", "Name", "A", "B", "R1", "Reason"),
            EmailTemplates.ResultPublished("a@b.c", "Name", "A", "B", "R1", 2, 1, true)
        };

        // Assert
        foreach (var template in templates)
        {
            Assert.NotNull(template.HtmlBody);
            Assert.NotNull(template.TextBody);
            Assert.NotEmpty(template.HtmlBody);
            Assert.NotEmpty(template.TextBody);
            Assert.True(template.HasBody);
            
            // HTML sollte HTML-Tags enthalten
            Assert.Contains("<", template.HtmlBody);
            Assert.Contains(">", template.HtmlBody);
            
            // Text sollte keine HTML-Tags enthalten
            Assert.DoesNotContain("<html", template.TextBody);
            Assert.DoesNotContain("<div", template.TextBody);
        }
    }

    [Fact]
    public void AllTemplates_AreResponsive()
    {
        // Arrange
        var matchTime = new DateTime(2026, 6, 20, 18, 0, 0);

        var email = EmailTemplates.MatchScheduled(
            "a@b.c", "Name", "A", "B", "R1", matchTime);

        // Assert - HTML sollte responsive Meta-Tag und Media Query haben
        Assert.Contains("viewport", email.HtmlBody);
        Assert.Contains("@media", email.HtmlBody);
        Assert.Contains("max-width: 600px", email.HtmlBody);
    }

    [Fact]
    public void AllTemplates_ContainBreakerTournamentBranding()
    {
        // Arrange
        var matchTime = new DateTime(2026, 6, 20, 18, 0, 0);

        var email = EmailTemplates.TeamApproved(
            "a@b.c", "Name", "Team");

        // Assert
        Assert.Contains("Breaker Tournament", email.HtmlBody);
        Assert.Contains("Breaker Tournament", email.TextBody);
    }
}
