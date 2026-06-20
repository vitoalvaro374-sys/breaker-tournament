using BreakerTournament.Models;
using BreakerTournament.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace BreakerTournament.Tests.Email;

public class EmailServiceTests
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
    public async Task SendEmailAsync_WhenDisabled_ReturnsTrue()
    {
        // Arrange
        var options = new EmailOptions { Enabled = false };
        var logger = CreateMockLogger();
        var service = new EmailService(CreateOptions(options), logger.Object);

        var message = new EmailMessage
        {
            To = "test@example.com",
            Subject = "Test",
            TextBody = "Test content"
        };

        // Act
        var result = await service.SendEmailAsync(message);

        // Assert
        Assert.True(result);
        Assert.False(service.IsEnabled);

        // Verify logging
        logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("deaktiviert")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public void EmailService_WhenEnabledWithInvalidConfig_DisablesItself()
    {
        // Arrange
        var options = new EmailOptions
        {
            Enabled = true,
            Host = "", // Invalid: Host fehlt
            Port = 587,
            Username = "",
            Password = "",
            FromAddress = ""
        };
        var logger = CreateMockLogger();

        // Act
        var service = new EmailService(CreateOptions(options), logger.Object);

        // Assert
        Assert.False(service.IsEnabled); // Service sollte sich selbst deaktivieren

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
    public async Task SendEmailAsync_WithNullMessage_ThrowsArgumentNullException()
    {
        // Arrange
        var options = new EmailOptions { Enabled = false };
        var logger = CreateMockLogger();
        var service = new EmailService(CreateOptions(options), logger.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => service.SendEmailAsync(null!));
    }

    [Fact]
    public async Task SendEmailAsync_WithoutRecipient_ReturnsFalse()
    {
        // Arrange
        var options = new EmailOptions { Enabled = false };
        var logger = CreateMockLogger();
        var service = new EmailService(CreateOptions(options), logger.Object);

        var message = new EmailMessage
        {
            To = "",
            Subject = "Test",
            TextBody = "Test content"
        };

        // Act
        var result = await service.SendEmailAsync(message);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task SendEmailAsync_WithoutSubject_ReturnsFalse()
    {
        // Arrange
        var options = new EmailOptions { Enabled = false };
        var logger = CreateMockLogger();
        var service = new EmailService(CreateOptions(options), logger.Object);

        var message = new EmailMessage
        {
            To = "test@example.com",
            Subject = "",
            TextBody = "Test content"
        };

        // Act
        var result = await service.SendEmailAsync(message);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task SendEmailAsync_WithoutBody_ReturnsFalse()
    {
        // Arrange
        var options = new EmailOptions { Enabled = false };
        var logger = CreateMockLogger();
        var service = new EmailService(CreateOptions(options), logger.Object);

        var message = new EmailMessage
        {
            To = "test@example.com",
            Subject = "Test",
            HtmlBody = "",
            TextBody = ""
        };

        // Act
        var result = await service.SendEmailAsync(message);

        // Assert
        Assert.False(result);
        Assert.False(message.HasBody);
    }

    [Fact]
    public async Task SendEmailAsync_LogsMaskedEmail()
    {
        // Arrange
        var options = new EmailOptions { Enabled = false };
        var logger = CreateMockLogger();
        var service = new EmailService(CreateOptions(options), logger.Object);

        var message = new EmailMessage
        {
            To = "testuser@example.com",
            Subject = "Test",
            TextBody = "Test content"
        };

        // Act
        await service.SendEmailAsync(message);

        // Assert - E-Mail sollte maskiert sein
        logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => !v.ToString()!.Contains("testuser@example.com")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);

        logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("t***@e***.com")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public void EmailOptions_Validate_ReturnsFalseWhenEnabledWithMissingHost()
    {
        // Arrange
        var options = new EmailOptions
        {
            Enabled = true,
            Host = "",
            Username = "user",
            Password = "pass",
            FromAddress = "from@example.com"
        };

        // Act
        var isValid = options.IsValid();

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public void EmailOptions_Validate_ReturnsTrueWhenDisabled()
    {
        // Arrange
        var options = new EmailOptions
        {
            Enabled = false,
            Host = "",
            Username = "",
            Password = "",
            FromAddress = ""
        };

        // Act
        var isValid = options.IsValid();

        // Assert
        Assert.True(isValid); // Bei Disabled ist Konfiguration egal
    }

    [Fact]
    public void EmailOptions_Validate_ReturnsTrueWhenEnabledWithCompleteConfig()
    {
        // Arrange
        var options = new EmailOptions
        {
            Enabled = true,
            Host = "smtp.example.com",
            Port = 587,
            Username = "user",
            Password = "pass",
            FromAddress = "from@example.com"
        };

        // Act
        var isValid = options.IsValid();

        // Assert
        Assert.True(isValid);
    }
}
