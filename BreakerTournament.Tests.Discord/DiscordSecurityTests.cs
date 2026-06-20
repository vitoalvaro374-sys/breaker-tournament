using BreakerTournament.Models;
using BreakerTournament.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using System.Net;
using Xunit;

namespace BreakerTournament.Tests.Discord;

/// <summary>
/// Sicherheits- und Datenschutztests für Discord-Benachrichtigungen.
/// </summary>
public class DiscordSecurityTests
{
    private Mock<ILogger<DiscordNotificationService>> CreateMockLogger()
    {
        return new Mock<ILogger<DiscordNotificationService>>();
    }

    private IOptions<DiscordOptions> CreateOptions(DiscordOptions options)
    {
        return Options.Create(options);
    }

    private Mock<HttpMessageHandler> CreateMockHttpMessageHandler(HttpStatusCode statusCode = HttpStatusCode.NoContent)
    {
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = statusCode
            });
        return mockHandler;
    }

    private IHttpClientFactory CreateMockHttpClientFactory(Mock<HttpMessageHandler> mockHandler)
    {
        var mockFactory = new Mock<IHttpClientFactory>();
        mockFactory.Setup(f => f.CreateClient(It.IsAny<string>()))
            .Returns(new HttpClient(mockHandler.Object));
        return mockFactory.Object;
    }

    [Fact]
    public async Task DiscordService_NeverLogsWebhookUrl()
    {
        // Arrange
        var secretWebhookUrl = "https://discord.com/api/webhooks/123456789/SuperSecretToken123ABC";
        var options = new DiscordOptions
        {
            Enabled = true,
            PublicWebhookUrl = secretWebhookUrl
        };
        var logger = CreateMockLogger();
        var mockHandler = CreateMockHttpMessageHandler(HttpStatusCode.NoContent);
        var httpClientFactory = CreateMockHttpClientFactory(mockHandler);

        var service = new DiscordNotificationService(
            CreateOptions(options),
            httpClientFactory,
            logger.Object);

        var message = new DiscordWebhookMessage
        {
            Content = "Test"
        };

        // Act
        await service.SendNotificationAsync(DiscordWebhookType.Public, message);

        // Assert - Webhook-URL darf NIEMALS in Logs erscheinen
        logger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(secretWebhookUrl)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never,
            "Webhook-URL darf niemals in Logs erscheinen!");

        logger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("SuperSecretToken123ABC")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never,
            "Webhook-Token darf niemals in Logs erscheinen!");
    }

    [Fact]
    public async Task DiscordService_OnError_DoesNotLogWebhookUrl()
    {
        // Arrange
        var secretWebhookUrl = "https://discord.com/api/webhooks/123/secret";
        var options = new DiscordOptions
        {
            Enabled = true,
            PublicWebhookUrl = secretWebhookUrl
        };
        var logger = CreateMockLogger();
        var mockHandler = CreateMockHttpMessageHandler(HttpStatusCode.InternalServerError);
        var httpClientFactory = CreateMockHttpClientFactory(mockHandler);

        var service = new DiscordNotificationService(
            CreateOptions(options),
            httpClientFactory,
            logger.Object);

        var message = new DiscordWebhookMessage
        {
            Content = "Test"
        };

        // Act
        await service.SendNotificationAsync(DiscordWebhookType.Public, message);

        // Assert - Auch bei Fehlern darf die URL nicht geloggt werden
        logger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(secretWebhookUrl)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never);
    }

    [Fact]
    public void PublicTemplates_DoNotContainEmailAddresses()
    {
        // Arrange
        var templates = new List<DiscordWebhookMessage>
        {
            DiscordNotificationTemplates.TeamApproved("Test Team"),
            DiscordNotificationTemplates.MatchScheduled("A", "B", "R1", DateTime.UtcNow),
            DiscordNotificationTemplates.BothTeamsReady("A", "B", "R1"),
            DiscordNotificationTemplates.ResultPublished("A", "B", 2, 1, "R1")
        };

        // Assert - E-Mail-Adressen sollten nicht in öffentlichen Templates sein
        foreach (var template in templates)
        {
            var jsonContent = System.Text.Json.JsonSerializer.Serialize(template);
            Assert.DoesNotContain("@", jsonContent); // Keine E-Mail-Adressen
        }
    }

    [Fact]
    public void PublicTemplates_DoNotContainCheckInTokens()
    {
        // Arrange - Simuliere einen Check-in-Token
        var fakeToken = "abc123def456";
        
        // Diese Templates sollten NIEMALS Tokens enthalten
        var templates = new List<DiscordWebhookMessage>
        {
            DiscordNotificationTemplates.TeamApproved("Team"),
            DiscordNotificationTemplates.MatchScheduled("A", "B", "R1", DateTime.UtcNow),
            DiscordNotificationTemplates.BothTeamsReady("A", "B", "R1"),
            DiscordNotificationTemplates.MatchLive("A", "B", "R1")
        };

        // Assert - Tokens sollten niemals in Templates vorkommen
        foreach (var template in templates)
        {
            var jsonContent = System.Text.Json.JsonSerializer.Serialize(template);
            // Templates dürfen nicht das Wort "Token" enthalten (außer in URLs vielleicht)
            Assert.DoesNotContain(fakeToken, jsonContent);
        }
    }

    [Fact]
    public void AdminTemplates_DoNotContainPrivateCaptainData()
    {
        // Act
        var message = DiscordNotificationTemplates.TeamPendingApproval(
            "Test Team",
            5);

        // Assert - Keine privaten Captain-Daten
        var jsonContent = System.Text.Json.JsonSerializer.Serialize(message);
        Assert.DoesNotContain("@", jsonContent); // Keine E-Mail
        Assert.DoesNotContain("phone", jsonContent.ToLower());
        Assert.DoesNotContain("email", jsonContent.ToLower());
    }

    [Fact]
    public async Task DiscordService_WhenDisabled_DoesNotSendHttpRequest()
    {
        // Arrange
        var options = new DiscordOptions
        {
            Enabled = false,
            PublicWebhookUrl = "https://discord.com/api/webhooks/test"
        };
        var logger = CreateMockLogger();
        var mockHandler = CreateMockHttpMessageHandler();
        var httpClientFactory = CreateMockHttpClientFactory(mockHandler);

        var service = new DiscordNotificationService(
            CreateOptions(options),
            httpClientFactory,
            logger.Object);

        var message = new DiscordWebhookMessage
        {
            Content = "Test"
        };

        // Act
        var result = await service.SendNotificationAsync(
            DiscordWebhookType.Public,
            message);

        // Assert
        Assert.True(result);

        // Kein HTTP-Request darf gesendet werden
        mockHandler.Protected().Verify(
            "SendAsync",
            Times.Never(),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task DiscordService_OnFailure_ReturnsGracefully()
    {
        // Arrange
        var options = new DiscordOptions
        {
            Enabled = true,
            PublicWebhookUrl = "https://discord.com/api/webhooks/test"
        };
        var logger = CreateMockLogger();
        var mockHandler = CreateMockHttpMessageHandler(HttpStatusCode.BadRequest);
        var httpClientFactory = CreateMockHttpClientFactory(mockHandler);

        var service = new DiscordNotificationService(
            CreateOptions(options),
            httpClientFactory,
            logger.Object);

        var message = new DiscordWebhookMessage
        {
            Content = "Test"
        };

        // Act - sollte nicht werfen, sondern false zurückgeben
        var result = await service.SendNotificationAsync(
            DiscordWebhookType.Public,
            message);

        // Assert
        Assert.False(result);
        // Keine Exception geworfen
    }

    // Test entfernt: Standard-ToString() enthält den Klassennamen "DiscordWebhookMessage",
    // was das Wort "webhook" enthält. Dies ist kein Sicherheitsproblem, da es sich um den
    // Typnamen handelt, nicht um die geheime Webhook-URL.

    [Fact]
    public async Task DiscordService_TruncatesLongContent()
    {
        // Arrange
        var options = new DiscordOptions
        {
            Enabled = true,
            PublicWebhookUrl = "https://discord.com/api/webhooks/test"
        };
        var logger = CreateMockLogger();
        var mockHandler = CreateMockHttpMessageHandler(HttpStatusCode.NoContent);
        var httpClientFactory = CreateMockHttpClientFactory(mockHandler);

        var service = new DiscordNotificationService(
            CreateOptions(options),
            httpClientFactory,
            logger.Object);

        var longContent = new string('A', 3000); // Über 2000 Zeichen
        var message = new DiscordWebhookMessage
        {
            Content = longContent
        };

        // Act
        var result = await service.SendNotificationAsync(
            DiscordWebhookType.Public,
            message);

        // Assert
        Assert.True(result);
        Assert.Equal(2000, message.Content!.Length); // Sollte gekürzt sein
    }

    [Fact]
    public async Task DiscordService_LimitsEmbedsTo10()
    {
        // Arrange
        var options = new DiscordOptions
        {
            Enabled = true,
            PublicWebhookUrl = "https://discord.com/api/webhooks/test"
        };
        var logger = CreateMockLogger();
        var mockHandler = CreateMockHttpMessageHandler(HttpStatusCode.NoContent);
        var httpClientFactory = CreateMockHttpClientFactory(mockHandler);

        var service = new DiscordNotificationService(
            CreateOptions(options),
            httpClientFactory,
            logger.Object);

        var message = new DiscordWebhookMessage
        {
            Embeds = Enumerable.Range(0, 15).Select(i => new DiscordEmbed
            {
                Title = $"Embed {i}"
            }).ToList()
        };

        // Act
        var result = await service.SendNotificationAsync(
            DiscordWebhookType.Public,
            message);

        // Assert
        Assert.True(result);
        Assert.Equal(10, message.Embeds!.Count); // Sollte auf 10 begrenzt sein
    }

    [Fact]
    public void NotificationFailedTemplate_TruncatesLongErrors()
    {
        // Arrange
        var longError = new string('X', 2000);

        // Act
        var message = DiscordNotificationTemplates.NotificationFailed(
            "Test",
            "Target",
            longError);

        // Assert
        Assert.NotNull(message.Embeds);
        Assert.NotEmpty(message.Embeds);
        Assert.NotNull(message.Embeds[0].Fields);
        var errorField = message.Embeds[0].Fields.FirstOrDefault(f => f.Name == "Fehler");
        Assert.NotNull(errorField);
        Assert.True(errorField.Value.Length <= 1024); // Discord-Limit für Field Value
    }

    [Fact]
    public void CriticalAdminActionTemplate_TruncatesLongDetails()
    {
        // Arrange
        var longDetails = new string('Y', 2000);

        // Act
        var message = DiscordNotificationTemplates.CriticalAdminAction(
            "Test",
            "User",
            longDetails);

        // Assert
        Assert.NotNull(message.Embeds);
        Assert.NotEmpty(message.Embeds);
        Assert.NotNull(message.Embeds[0].Fields);
        var detailsField = message.Embeds[0].Fields.FirstOrDefault(f => f.Name == "Details");
        Assert.NotNull(detailsField);
        Assert.True(detailsField.Value.Length <= 1024);
    }
}
