using Xunit;
using Moq;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using BreakerTournament.Services;
using BreakerTournament.Data;
using BreakerTournament.Models;

namespace BreakerTournament.Tests.Audit;

public class AuditServiceTests
{
    private ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private IHttpContextAccessor CreateHttpContextAccessor(string userId, string userName, string role, string? ipAddress = "127.0.0.1")
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, userName),
            new Claim(ClaimTypes.Role, role)
        };

        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);

        var httpContext = new DefaultHttpContext
        {
            User = principal
        };

        if (ipAddress != null)
        {
            httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse(ipAddress);
        }

        var mockAccessor = new Mock<IHttpContextAccessor>();
        mockAccessor.Setup(a => a.HttpContext).Returns(httpContext);

        return mockAccessor.Object;
    }

    [Fact]
    public async Task LogAsync_CreatesAuditEntry_WithUserInfo()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var httpContextAccessor = CreateHttpContextAccessor("user123", "TestUser", "Administrator");
        var service = new AuditService(context, httpContextAccessor);

        // Act
        await service.LogAsync("TestAction", "TestEntity", 42, "Test details");

        // Assert
        var entry = await context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(entry);
        Assert.Equal("TestAction", entry.Action);
        Assert.Equal("TestEntity", entry.Entity);
        Assert.Equal(42, entry.EntityId);
        Assert.Equal("Test details", entry.Details);
        Assert.Equal("TestUser", entry.UserName);
        Assert.Equal("Administrator", entry.UserRole);
        Assert.NotNull(entry.IpAddressHash);
    }

    [Fact]
    public async Task LogAsync_HashesIpAddress_NotPlaintext()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var httpContextAccessor = CreateHttpContextAccessor("user123", "TestUser", "Administrator", "192.168.1.100");
        var service = new AuditService(context, httpContextAccessor);

        // Act
        await service.LogAsync("TestAction", "TestEntity");

        // Assert
        var entry = await context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(entry);
        Assert.NotNull(entry.IpAddressHash);
        Assert.DoesNotContain("192.168.1.100", entry.IpAddressHash); // IP nicht im Klartext
        Assert.True(entry.IpAddressHash.Length <= 16); // Gekürzt
    }

    [Fact]
    public async Task LogAsync_SanitizesTokens_InDetails()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var httpContextAccessor = CreateHttpContextAccessor("user123", "TestUser", "Administrator");
        var service = new AuditService(context, httpContextAccessor);

        var detailsWithToken = "User checked in with token abc123def456ghi789jkl012mno345pqr678stu901vwx234yz567";

        // Act
        await service.LogAsync("CheckIn", "Match", 1, detailsWithToken);

        // Assert
        var entry = await context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(entry);
        Assert.DoesNotContain("abc123def456ghi789jkl012mno345pqr678stu901vwx234yz567", entry.Details);
        Assert.Contains("[TOKEN_REMOVED]", entry.Details);
    }

    [Fact]
    public async Task LogAsync_RedactsUrlParameters_WithSecrets()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var httpContextAccessor = CreateHttpContextAccessor("user123", "TestUser", "Administrator");
        var service = new AuditService(context, httpContextAccessor);

        var detailsWithUrl = "Webhook sent to https://discord.com/api/webhooks/123/secret?token=abc123&password=test123";

        // Act
        await service.LogAsync("SendWebhook", "Notification", 1, detailsWithUrl);

        // Assert
        var entry = await context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(entry);
        Assert.DoesNotContain("abc123", entry.Details);
        Assert.DoesNotContain("test123", entry.Details);
        Assert.Contains("token=[REDACTED]", entry.Details);
        Assert.Contains("password=[REDACTED]", entry.Details);
    }

    [Fact]
    public async Task LogAsync_MasksEmailAddresses_PartiallyOnly()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var httpContextAccessor = CreateHttpContextAccessor("user123", "TestUser", "Administrator");
        var service = new AuditService(context, httpContextAccessor);

        var detailsWithEmail = "Email sent to john.doe@example.com successfully";

        // Act
        await service.LogAsync("SendEmail", "Notification", 1, detailsWithEmail);

        // Assert
        var entry = await context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(entry);
        Assert.DoesNotContain("john.doe@example.com", entry.Details); // Vollständige Email nicht vorhanden
        Assert.Contains("j***@example.com", entry.Details); // Maskiert, Domain bleibt
    }

    [Fact]
    public async Task LogAsync_RecordsUserRole_Administrator()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var httpContextAccessor = CreateHttpContextAccessor("admin1", "AdminUser", "Administrator");
        var service = new AuditService(context, httpContextAccessor);

        // Act
        await service.LogAsync("DeleteTeam", "Team", 5);

        // Assert
        var entry = await context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(entry);
        Assert.Equal("Administrator", entry.UserRole);
    }

    [Fact]
    public async Task LogAsync_RecordsUserRole_Moderator()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var httpContextAccessor = CreateHttpContextAccessor("mod1", "ModUser", "Moderator");
        var service = new AuditService(context, httpContextAccessor);

        // Act
        await service.LogAsync("ResetCheckIn", "MatchCheckIn", 10);

        // Assert
        var entry = await context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(entry);
        Assert.Equal("Moderator", entry.UserRole);
    }

    [Fact]
    public async Task LogAsync_HandlesAnonymousUser_Gracefully()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var mockAccessor = new Mock<IHttpContextAccessor>();
        mockAccessor.Setup(a => a.HttpContext).Returns(new DefaultHttpContext()); // Kein User

        var service = new AuditService(context, mockAccessor.Object);

        // Act
        await service.LogAsync("PublicAction", "Entity", 1);

        // Assert
        var entry = await context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(entry);
        Assert.Equal("Anonymous", entry.UserName);
        Assert.Equal("User", entry.UserRole);
    }

    [Fact]
    public async Task LogAsync_NullDetails_DoesNotThrow()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var httpContextAccessor = CreateHttpContextAccessor("user123", "TestUser", "Administrator");
        var service = new AuditService(context, httpContextAccessor);

        // Act & Assert
        var exception = await Record.ExceptionAsync(async () =>
            await service.LogAsync("Action", "Entity", 1, null));

        Assert.Null(exception);
    }

    [Fact]
    public async Task LogAsync_EmptyDetails_DoesNotSanitize()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var httpContextAccessor = CreateHttpContextAccessor("user123", "TestUser", "Administrator");
        var service = new AuditService(context, httpContextAccessor);

        // Act
        await service.LogAsync("Action", "Entity", 1, "");

        // Assert
        var entry = await context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(entry);
        Assert.Equal("", entry.Details);
    }
}
