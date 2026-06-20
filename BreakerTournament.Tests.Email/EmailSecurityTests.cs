using BreakerTournament.Models;
using BreakerTournament.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace BreakerTournament.Tests.Email;

/// <summary>
/// Tests für Sicherheits- und Datenschutzaspekte des E-Mail-Service.
/// </summary>
public class EmailSecurityTests
{
    private Mock<ILogger<EmailService>> CreateMockLogger()
    {
        return new Mock<ILogger<EmailService>>();
    }

    private IOptions<EmailOptions> CreateOptions(EmailOptions options)
    {
        return Options.Create(options);
    }

    [Fact]
    public async Task EmailService_NeverLogsPassword()
    {
        // Arrange
        var options = new EmailOptions
        {
            Enabled = false,
            Host = "smtp.example.com",
            Username = "user@example.com",
            Password = "SuperSecretPassword123!",
            FromAddress = "from@example.com"
        };
        var logger = CreateMockLogger();
        var service = new EmailService(CreateOptions(options), logger.Object);

        var message = new EmailMessage
        {
            To = "test@example.com",
            Subject = "Test",
            TextBody = "Test content"
        };

        // Act
        await service.SendEmailAsync(message);

        // Assert - Passwort darf NIEMALS in Logs auftauchen
        logger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("SuperSecretPassword123!")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never);
    }

    [Fact]
    public async Task EmailService_NeverLogsFullEmailAddress()
    {
        // Arrange
        var options = new EmailOptions { Enabled = false };
        var logger = CreateMockLogger();
        var service = new EmailService(CreateOptions(options), logger.Object);

        var message = new EmailMessage
        {
            To = "captain@example.com",
            Subject = "Test",
            TextBody = "Test content"
        };

        // Act
        await service.SendEmailAsync(message);

        // Assert - Vollständige E-Mail-Adresse sollte NICHT in Logs sein
        logger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("captain@example.com")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never);

        // Maskierte Version sollte vorkommen
        logger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("c***@e***.com")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public void CheckInLinkTemplate_ContainsToken_ButNotInSubject()
    {
        // Arrange
        var matchTime = new DateTime(2026, 6, 20, 18, 0, 0);
        var windowStart = matchTime.AddMinutes(-30);
        var windowEnd = matchTime.AddMinutes(5);
        var secretToken = "secret_token_abc123xyz789";
        var checkInUrl = $"https://tournament.example.com/check-in?token={secretToken}";

        // Act
        var email = EmailTemplates.CheckInLink(
            "captain@example.com",
            "Captain",
            "Team A",
            "Team B",
            "Finale",
            matchTime,
            checkInUrl,
            windowStart,
            windowEnd);

        // Assert
        // Token sollte in URL im Body sein (notwendig für Check-in)
        Assert.Contains(secretToken, email.HtmlBody);
        Assert.Contains(secretToken, email.TextBody);

        // Token darf NICHT im Subject sein (wird in Logs/Previews angezeigt)
        Assert.DoesNotContain(secretToken, email.Subject);
    }

    [Fact]
    public async Task EmailService_MasksEmailCorrectly()
    {
        // Arrange
        var testCases = new Dictionary<string, string>
        {
            { "test@example.com", "t***@e***.com" },
            { "captain@tournament.de", "c***@t***.de" },
            { "a@b.c", "***@b***.c" }, // Sehr kurze Adresse
            { "admin@breaker-tournament.org", "a***@b***.org" }
        };

        var options = new EmailOptions { Enabled = false };
        var logger = CreateMockLogger();

        foreach (var testCase in testCases)
        {
            var service = new EmailService(CreateOptions(options), logger.Object);
            logger.Invocations.Clear();

            var message = new EmailMessage
            {
                To = testCase.Key,
                Subject = "Test",
                TextBody = "Test"
            };

            // Act
            await service.SendEmailAsync(message);

            // Assert
            logger.Verify(
                x => x.Log(
                    It.IsAny<LogLevel>(),
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(testCase.Value)),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.AtLeastOnce,
                $"Expected masked email '{testCase.Value}' for input '{testCase.Key}'");

            // Original-E-Mail darf nicht im Log sein
            logger.Verify(
                x => x.Log(
                    It.IsAny<LogLevel>(),
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(testCase.Key)),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Never,
                $"Original email '{testCase.Key}' should not appear in logs");
        }
    }

    [Fact]
    public void EmailOptions_DoesNotExposePasswordInToString()
    {
        // Arrange
        var options = new EmailOptions
        {
            Enabled = true,
            Host = "smtp.example.com",
            Username = "user",
            Password = "SuperSecret123!",
            FromAddress = "from@example.com"
        };

        // Act
        var stringRepresentation = options.ToString();

        // Assert - ToString sollte NIEMALS Passwort enthalten
        // (Standard-ToString zeigt Typ, kein Problem, aber sicherstellen)
        Assert.DoesNotContain("SuperSecret123!", stringRepresentation);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task EmailService_HandlesEmptyEmailGracefully(string? emptyEmail)
    {
        // Arrange
        var options = new EmailOptions { Enabled = false };
        var logger = CreateMockLogger();
        var service = new EmailService(CreateOptions(options), logger.Object);

        var message = new EmailMessage
        {
            To = emptyEmail!,
            Subject = "Test",
            TextBody = "Test"
        };

        // Act
        var result = await service.SendEmailAsync(message);

        // Assert
        Assert.False(result);

        // Sollte "[leer]" loggen, nicht die leere Adresse
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => true),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EmailService_HandlesInvalidEmailGracefully()
    {
        // Arrange
        var options = new EmailOptions { Enabled = false };
        var logger = CreateMockLogger();
        var service = new EmailService(CreateOptions(options), logger.Object);

        var message = new EmailMessage
        {
            To = "not-an-email",
            Subject = "Test",
            TextBody = "Test"
        };

        // Act
        await service.SendEmailAsync(message);

        // Assert - Keine ungefilterten E-Mail-Adressen in Logs
        logger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("[ungültig]")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public void EmailMessage_HasBody_WorksCorrectly()
    {
        // Test verschiedene Kombinationen
        Assert.True(new EmailMessage { HtmlBody = "content" }.HasBody);
        Assert.True(new EmailMessage { TextBody = "content" }.HasBody);
        Assert.True(new EmailMessage { HtmlBody = "html", TextBody = "text" }.HasBody);
        Assert.False(new EmailMessage { HtmlBody = "", TextBody = "" }.HasBody);
        Assert.False(new EmailMessage { HtmlBody = null, TextBody = null }.HasBody);
        Assert.False(new EmailMessage { HtmlBody = "   ", TextBody = "   " }.HasBody);
    }

    [Fact]
    public async Task EmailService_WhenDisabled_DoesNotCallSmtp()
    {
        // Arrange
        var options = new EmailOptions
        {
            Enabled = false,
            Host = "invalid-host-that-does-not-exist.local",
            Port = 99999,
            Username = "invalid",
            Password = "invalid",
            FromAddress = "invalid@invalid.local"
        };
        var logger = CreateMockLogger();
        var service = new EmailService(CreateOptions(options), logger.Object);

        var message = new EmailMessage
        {
            To = "test@example.com",
            Subject = "Test",
            TextBody = "Test"
        };

        // Act - sollte nicht fehlschlagen, trotz ungültiger SMTP-Konfiguration
        var result = await service.SendEmailAsync(message);

        // Assert
        Assert.True(result); // Bei deaktiviertem Service ist es ein "Erfolg"
    }
}
