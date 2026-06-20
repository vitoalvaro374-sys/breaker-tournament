using BreakerTournament.Data;
using BreakerTournament.Models;
using BreakerTournament.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xunit;

namespace BreakerTournament.Tests.CheckInToken;

public class CheckInTokenServiceTests
{
    private ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private CheckInTokenService CreateService(ApplicationDbContext context)
    {
        var logger = new Moq.Mock<ILogger<CheckInTokenService>>().Object;
        return new CheckInTokenService(context, logger);
    }

    private async Task<(Tournament tournament, Team team1, Team team2, Match match)> SeedTestData(
        ApplicationDbContext context,
        DateTime? scheduledTime = null)
    {
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(30),
            MaxTeams = 16,
            Status = TournamentStatus.InProgress,
            RegistrationOpen = false,
            Description = "Test tournament for token check-in"
        };

        var team1 = new Team
        {
            TeamName = "Team Alpha",
            Tag = "TMA",
            CaptainName = "Captain Alpha",
            CaptainEmail = "alpha@test.com",
            Status = RegistrationStatus.Approved
        };

        var team2 = new Team
        {
            TeamName = "Team Beta",
            Tag = "TMB",
            CaptainName = "Captain Beta",
            CaptainEmail = "beta@test.com",
            Status = RegistrationStatus.Approved
        };

        var match = new Match
        {
            TournamentId = 1,
            Team1Id = 1,
            Team2Id = 2,
            ScheduledTime = scheduledTime ?? DateTime.UtcNow.AddHours(1),
            Status = MatchStatus.Scheduled,
            Round = "Runde 1"
        };

        context.Tournaments.Add(tournament);
        context.Teams.Add(team1);
        context.Teams.Add(team2);
        context.Matches.Add(match);
        await context.SaveChangesAsync();

        return (tournament, team1, team2, match);
    }

    [Fact]
    public async Task GenerateToken_Success_CreatesTokenAndHash()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(context);
        var expiresAt = DateTime.UtcNow.AddHours(2);

        // Act
        var (plainToken, tokenEntity) = await service.GenerateTokenAsync(
            match.Id, team1.Id, expiresAt);

        // Assert
        Assert.NotNull(plainToken);
        Assert.NotEmpty(plainToken);
        Assert.NotNull(tokenEntity);
        Assert.Equal(match.Id, tokenEntity.MatchId);
        Assert.Equal(team1.Id, tokenEntity.TeamId);
        Assert.Equal(expiresAt, tokenEntity.ExpiresAt);
        Assert.False(tokenEntity.IsRevoked);
        Assert.Null(tokenEntity.UsedAt);
        
        // Hash sollte 64 Zeichen lang sein (SHA-256 hex)
        Assert.Equal(64, tokenEntity.TokenHash.Length);
        
        // Token sollte nicht gleich Hash sein
        Assert.NotEqual(plainToken, tokenEntity.TokenHash);
    }

    [Fact]
    public async Task ValidateToken_ValidToken_ReturnsSuccess()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(context);
        var expiresAt = DateTime.UtcNow.AddHours(2);
        var (plainToken, _) = await service.GenerateTokenAsync(
            match.Id, team1.Id, expiresAt);

        // Act
        var (isValid, errorMessage, token, returnedMatch, returnedTeam) = 
            await service.ValidateTokenAsync(plainToken);

        // Assert
        Assert.True(isValid);
        Assert.Null(errorMessage);
        Assert.NotNull(token);
        Assert.NotNull(returnedMatch);
        Assert.NotNull(returnedTeam);
        Assert.Equal(match.Id, token.MatchId);
        Assert.Equal(team1.Id, token.TeamId);
    }

    [Fact]
    public async Task ValidateToken_InvalidToken_ReturnsFailure()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        await SeedTestData(context);
        var invalidToken = "invalid-token-12345";

        // Act
        var (isValid, errorMessage, _, _, _) = 
            await service.ValidateTokenAsync(invalidToken);

        // Assert
        Assert.False(isValid);
        Assert.NotNull(errorMessage);
        Assert.Contains("ungültig", errorMessage.ToLower());
    }

    [Fact]
    public async Task ValidateToken_ExpiredToken_ReturnsFailure()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(context);
        var expiredTime = DateTime.UtcNow.AddHours(-1); // Bereits abgelaufen
        var (plainToken, _) = await service.GenerateTokenAsync(
            match.Id, team1.Id, expiredTime);

        // Act
        var (isValid, errorMessage, _, _, _) = 
            await service.ValidateTokenAsync(plainToken);

        // Assert
        Assert.False(isValid);
        Assert.NotNull(errorMessage);
        Assert.Contains("abgelaufen", errorMessage.ToLower());
    }

    [Fact]
    public async Task ValidateToken_UsedToken_ReturnsFailure()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(context);
        var expiresAt = DateTime.UtcNow.AddHours(2);
        var (plainToken, tokenEntity) = await service.GenerateTokenAsync(
            match.Id, team1.Id, expiresAt);
        
        // Markiere Token als verwendet
        await service.MarkTokenAsUsedAsync(tokenEntity.Id);

        // Act
        var (isValid, errorMessage, _, _, _) = 
            await service.ValidateTokenAsync(plainToken);

        // Assert
        Assert.False(isValid);
        Assert.NotNull(errorMessage);
        Assert.Contains("verwendet", errorMessage.ToLower());
    }

    [Fact]
    public async Task ValidateToken_RevokedToken_ReturnsFailure()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(context);
        var expiresAt = DateTime.UtcNow.AddHours(2);
        var (plainToken, tokenEntity) = await service.GenerateTokenAsync(
            match.Id, team1.Id, expiresAt);
        
        // Widerrufe Token
        await service.RevokeTokenAsync(tokenEntity.Id);

        // Act
        var (isValid, errorMessage, _, _, _) = 
            await service.ValidateTokenAsync(plainToken);

        // Assert
        Assert.False(isValid);
        Assert.NotNull(errorMessage);
        Assert.Contains("widerrufen", errorMessage.ToLower());
    }

    [Fact]
    public async Task GenerateToken_RevokesOldTokens()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(context);
        var expiresAt = DateTime.UtcNow.AddHours(2);
        
        // Erzeuge erstes Token
        var (oldToken, oldTokenEntity) = await service.GenerateTokenAsync(
            match.Id, team1.Id, expiresAt);
        
        // Act - Erzeuge zweites Token
        var (newToken, newTokenEntity) = await service.GenerateTokenAsync(
            match.Id, team1.Id, expiresAt);

        // Assert
        // Altes Token sollte widerrufen sein
        var oldTokenFromDb = await context.MatchCheckInTokens.FindAsync(oldTokenEntity.Id);
        Assert.NotNull(oldTokenFromDb);
        Assert.True(oldTokenFromDb.IsRevoked);
        
        // Neues Token sollte aktiv sein
        Assert.False(newTokenEntity.IsRevoked);
        Assert.NotEqual(oldToken, newToken);
    }

    [Fact]
    public async Task MarkTokenAsUsed_Success_SetsUsedAt()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(context);
        var expiresAt = DateTime.UtcNow.AddHours(2);
        var (_, tokenEntity) = await service.GenerateTokenAsync(
            match.Id, team1.Id, expiresAt);
        var beforeMark = DateTime.UtcNow;

        // Act
        await service.MarkTokenAsUsedAsync(tokenEntity.Id);

        // Assert
        var updatedToken = await context.MatchCheckInTokens.FindAsync(tokenEntity.Id);
        Assert.NotNull(updatedToken);
        Assert.NotNull(updatedToken.UsedAt);
        Assert.True(updatedToken.UsedAt >= beforeMark);
    }

    [Fact]
    public async Task MarkTokenAsUsed_AlreadyUsed_ThrowsException()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(context);
        var expiresAt = DateTime.UtcNow.AddHours(2);
        var (_, tokenEntity) = await service.GenerateTokenAsync(
            match.Id, team1.Id, expiresAt);
        await service.MarkTokenAsUsedAsync(tokenEntity.Id);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await service.MarkTokenAsUsedAsync(tokenEntity.Id));
    }

    [Fact]
    public async Task GetActiveToken_HasActiveToken_ReturnsToken()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(context);
        var expiresAt = DateTime.UtcNow.AddHours(2);
        await service.GenerateTokenAsync(match.Id, team1.Id, expiresAt);

        // Act
        var activeToken = await service.GetActiveTokenAsync(match.Id, team1.Id);

        // Assert
        Assert.NotNull(activeToken);
        Assert.Equal(match.Id, activeToken.MatchId);
        Assert.Equal(team1.Id, activeToken.TeamId);
        Assert.False(activeToken.IsRevoked);
        Assert.Null(activeToken.UsedAt);
    }

    [Fact]
    public async Task GetActiveToken_NoActiveToken_ReturnsNull()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(context);

        // Act
        var activeToken = await service.GetActiveTokenAsync(match.Id, team1.Id);

        // Assert
        Assert.Null(activeToken);
    }

    [Fact]
    public async Task HashToken_SameInput_ProducesSameHash()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var token = "test-token-12345";

        // Act
        var hash1 = service.HashToken(token);
        var hash2 = service.HashToken(token);

        // Assert
        Assert.Equal(hash1, hash2);
        Assert.Equal(64, hash1.Length); // SHA-256 hex = 64 chars
    }

    [Fact]
    public async Task HashToken_DifferentInput_ProducesDifferentHash()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var token1 = "test-token-12345";
        var token2 = "test-token-67890";

        // Act
        var hash1 = service.HashToken(token1);
        var hash2 = service.HashToken(token2);

        // Assert
        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public async Task GeneratedTokens_AreUnique()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, team2, match) = await SeedTestData(context);
        var expiresAt = DateTime.UtcNow.AddHours(2);

        // Act
        var (token1, _) = await service.GenerateTokenAsync(match.Id, team1.Id, expiresAt);
        var (token2, _) = await service.GenerateTokenAsync(match.Id, team2.Id, expiresAt);

        // Assert
        Assert.NotEqual(token1, token2);
    }

    [Fact]
    public async Task RenewToken_CreatesNewAndRevokesOld()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(context);
        var expiresAt = DateTime.UtcNow.AddHours(2);
        var (oldToken, oldTokenEntity) = await service.GenerateTokenAsync(
            match.Id, team1.Id, expiresAt);

        // Act
        var (newToken, newTokenEntity) = await service.RenewTokenAsync(
            match.Id, team1.Id, expiresAt);

        // Assert
        Assert.NotEqual(oldToken, newToken);
        
        var oldTokenFromDb = await context.MatchCheckInTokens.FindAsync(oldTokenEntity.Id);
        Assert.NotNull(oldTokenFromDb);
        Assert.True(oldTokenFromDb.IsRevoked);
        
        Assert.False(newTokenEntity.IsRevoked);
        Assert.Null(newTokenEntity.UsedAt);
    }

    /// <summary>
    /// WICHTIGER SICHERHEITSTEST: Token darf niemals in Logs erscheinen.
    /// Dieser Test prüft, dass der Service korrekt loggt ohne Tokens preiszugeben.
    /// </summary>
    [Fact]
    public async Task TokensDoNotAppearInLogs()
    {
        // Arrange
        var loggedMessages = new List<string>();
        var loggerMock = new Moq.Mock<ILogger<CheckInTokenService>>();
        
        // Capture alle Log-Nachrichten
        loggerMock.Setup(x => x.Log(
            Moq.It.IsAny<LogLevel>(),
            Moq.It.IsAny<EventId>(),
            Moq.It.IsAny<Moq.It.IsAnyType>(),
            Moq.It.IsAny<Exception>(),
            Moq.It.IsAny<Func<Moq.It.IsAnyType, Exception, string>>()))
        .Callback<LogLevel, EventId, object, Exception, Delegate>((level, eventId, state, exception, formatter) =>
        {
            loggedMessages.Add(state.ToString() ?? "");
        });

        using var context = CreateInMemoryContext();
        var service = new CheckInTokenService(context, loggerMock.Object);
        var (_, team1, _, match) = await SeedTestData(context);
        var expiresAt = DateTime.UtcNow.AddHours(2);

        // Act
        var (plainToken, _) = await service.GenerateTokenAsync(match.Id, team1.Id, expiresAt);
        await service.ValidateTokenAsync(plainToken);

        // Assert
        foreach (var message in loggedMessages)
        {
            // Token darf NIEMALS in Logs erscheinen
            Assert.DoesNotContain(plainToken, message);
            
            // Auch Teile des Tokens sollten nicht erscheinen
            if (plainToken.Length > 10)
            {
                var tokenPart = plainToken.Substring(0, 10);
                Assert.DoesNotContain(tokenPart, message);
            }
        }

        // Logs sollten existieren (Service loggt aktiv)
        Assert.NotEmpty(loggedMessages);
    }
}
