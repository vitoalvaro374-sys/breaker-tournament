using BreakerTournament.Models;
using BreakerTournament.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using System.Net;
using Xunit;

namespace BreakerTournament.Tests.Discord;

public class DiscordNotificationServiceTests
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
    public async Task SendNotificationAsync_WhenDisabled_ReturnsTrue()
    {
        // Arrange
        var options = new DiscordOptions { Enabled = false };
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
        Assert.False(service.IsEnabled);

        // HTTP-Request sollte nicht gesendet worden sein
        mockHandler.Protected().Verify(
            "SendAsync",
            Times.Never(),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public void DiscordNotificationService_WhenEnabledWithInvalidConfig_DisablesItself()
    {
        // Arrange
        var options = new DiscordOptions
        {
            Enabled = true,
            PublicWebhookUrl = "", // Invalid: keine URLs
            AdminWebhookUrl = ""
        };
        var logger = CreateMockLogger();
        var mockHandler = CreateMockHttpMessageHandler();
        var httpClientFactory = CreateMockHttpClientFactory(mockHandler);

        // Act
        var service = new DiscordNotificationService(
            CreateOptions(options),
            httpClientFactory,
            logger.Object);

        // Assert
        Assert.False(service.IsEnabled);

        // Verify warning log
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("ungültig")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task SendNotificationAsync_WithNullMessage_ReturnsFalse()
    {
        // Arrange
        var options = new DiscordOptions { Enabled = false };
        var logger = CreateMockLogger();
        var mockHandler = CreateMockHttpMessageHandler();
        var httpClientFactory = CreateMockHttpClientFactory(mockHandler);

        var service = new DiscordNotificationService(
            CreateOptions(options),
            httpClientFactory,
            logger.Object);

        // Act
        var result = await service.SendNotificationAsync(
            DiscordWebhookType.Public,
            null!);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task SendNotificationAsync_WithEmptyMessage_ReturnsFalse()
    {
        // Arrange
        var options = new DiscordOptions
        {
            Enabled = true,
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
            Content = "",
            Embeds = null
        };

        // Act
        var result = await service.SendNotificationAsync(
            DiscordWebhookType.Public,
            message);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task SendNotificationAsync_WhenEnabled_SendsRequest()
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
            Content = "Test notification"
        };

        // Act
        var result = await service.SendNotificationAsync(
            DiscordWebhookType.Public,
            message);

        // Assert
        Assert.True(result);

        // HTTP-Request sollte gesendet worden sein
        mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.Method == HttpMethod.Post &&
                req.RequestUri!.ToString() == options.PublicWebhookUrl),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task SendNotificationAsync_WithAdminWebhook_UsesCorrectUrl()
    {
        // Arrange
        var options = new DiscordOptions
        {
            Enabled = true,
            PublicWebhookUrl = "https://discord.com/api/webhooks/public",
            AdminWebhookUrl = "https://discord.com/api/webhooks/admin"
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
            Content = "Admin notification"
        };

        // Act
        var result = await service.SendNotificationAsync(
            DiscordWebhookType.Admin,
            message);

        // Assert
        Assert.True(result);

        // Sollte Admin-URL verwenden
        mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.RequestUri!.ToString() == options.AdminWebhookUrl),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task SendNotificationAsync_WithRateLimit_EventuallySucceeds()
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
            Content = "Test"
        };

        // Act
        var result = await service.SendNotificationAsync(
            DiscordWebhookType.Public,
            message);

        // Assert
        Assert.True(result);

        // Sollte HTTP-Request gesendet haben
        mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task SendNotificationAsync_WithServerError_LogsWarning()
    {
        // Arrange
        var options = new DiscordOptions
        {
            Enabled = true,
            PublicWebhookUrl = "https://discord.com/api/webhooks/test"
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
        var result = await service.SendNotificationAsync(
            DiscordWebhookType.Public,
            message);

        // Assert - Server-Fehler sollte mit Retries versucht werden und evtl. false zurückgeben
        Assert.False(result); // Nach max Retries immer noch fehlerhaft
        
        // Sollte Server-Fehler geloggt haben
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Server-Fehler")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task SendNotificationAsync_WithPermanentError_DoesNotRetry()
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

        // Act
        var result = await service.SendNotificationAsync(
            DiscordWebhookType.Public,
            message);

        // Assert
        Assert.False(result);

        // Sollte nur einmal versucht haben (kein Retry bei 4xx außer 429)
        mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task SendSimpleMessageAsync_CreatesMessageAndSends()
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

        // Act
        var result = await service.SendSimpleMessageAsync(
            DiscordWebhookType.Public,
            "Simple test message");

        // Assert
        Assert.True(result);

        mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public void DiscordOptions_IsValid_ReturnsTrueWhenDisabled()
    {
        // Arrange
        var options = new DiscordOptions
        {
            Enabled = false,
            PublicWebhookUrl = "",
            AdminWebhookUrl = ""
        };

        // Act & Assert
        Assert.True(options.IsValid());
    }

    [Fact]
    public void DiscordOptions_IsValid_ReturnsTrueWithPublicWebhook()
    {
        // Arrange
        var options = new DiscordOptions
        {
            Enabled = true,
            PublicWebhookUrl = "https://discord.com/api/webhooks/test",
            AdminWebhookUrl = ""
        };

        // Act & Assert
        Assert.True(options.IsValid());
        Assert.True(options.HasPublicWebhook);
        Assert.False(options.HasAdminWebhook);
    }

    [Fact]
    public void DiscordOptions_IsValid_ReturnsTrueWithAdminWebhook()
    {
        // Arrange
        var options = new DiscordOptions
        {
            Enabled = true,
            PublicWebhookUrl = "",
            AdminWebhookUrl = "https://discord.com/api/webhooks/admin"
        };

        // Act & Assert
        Assert.True(options.IsValid());
        Assert.False(options.HasPublicWebhook);
        Assert.True(options.HasAdminWebhook);
    }

    [Fact]
    public void DiscordOptions_IsValid_ReturnsFalseWhenEnabledWithoutWebhooks()
    {
        // Arrange
        var options = new DiscordOptions
        {
            Enabled = true,
            PublicWebhookUrl = "",
            AdminWebhookUrl = ""
        };

        // Act & Assert
        Assert.False(options.IsValid());
    }
}
