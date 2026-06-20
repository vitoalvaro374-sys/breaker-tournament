using BreakerTournament.Data;
using BreakerTournament.Models;
using BreakerTournament.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using MatchModel = BreakerTournament.Models.Match;

namespace BreakerTournament.Tests.TournamentFormats;

public class SingleEliminationStrategyTests
{
    private ApplicationDbContext GetInMemoryDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public void SupportedFormat_ReturnsSingleElimination()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);

        // Act & Assert
        Assert.Equal(TournamentFormat.SingleElimination, strategy.SupportedFormat);
    }

    [Fact]
    public async Task ValidateConfigurationAsync_NoTeams_ReturnsError()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);

        var tournament = new Tournament
        {
            Name = "Test Tournament",
            Format = TournamentFormat.SingleElimination,
            StartDate = DateTime.Now,
            EndDate = DateTime.Now.AddDays(7),
            MaxTeams = 16
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        // Act
        var (isValid, errorMessage) = await strategy.ValidateConfigurationAsync(tournament.Id);

        // Assert
        Assert.False(isValid);
        Assert.NotNull(errorMessage);
        Assert.Contains("Mindestens 2 bestätigte Teams erforderlich", errorMessage);
    }

    [Fact]
    public async Task ValidateConfigurationAsync_WithEnoughTeams_ReturnsValid()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);

        var tournament = new Tournament
        {
            Name = "Test Tournament",
            Format = TournamentFormat.SingleElimination,
            StartDate = DateTime.Now,
            EndDate = DateTime.Now.AddDays(7),
            MaxTeams = 16
        };
        context.Tournaments.Add(tournament);

        // Füge Teams hinzu
        context.Teams.Add(new Team { TeamName = "Team 1", Status = RegistrationStatus.Approved });
        context.Teams.Add(new Team { TeamName = "Team 2", Status = RegistrationStatus.Approved });
        await context.SaveChangesAsync();

        // Act
        var (isValid, errorMessage) = await strategy.ValidateConfigurationAsync(tournament.Id);

        // Assert
        Assert.True(isValid);
        Assert.Null(errorMessage);
    }

    [Fact]
    public async Task GenerateMatchesAsync_DelegatesToBracketService()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();

        var expectedMatches = new List<MatchModel>
        {
            new MatchModel { Id = 1, Round = "Finale" },
            new MatchModel { Id = 2, Round = "Halbfinale" }
        };

        mockBracketService
            .Setup(s => s.GenerateSingleEliminationBracketAsync(It.IsAny<int>(), It.IsAny<bool>()))
            .ReturnsAsync(expectedMatches);

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);

        // Act
        var result = await strategy.GenerateMatchesAsync(1);

        // Assert
        Assert.Equal(expectedMatches, result);
        mockBracketService.Verify(s => s.GenerateSingleEliminationBracketAsync(1, false), Times.Once);
    }

    [Fact]
    public async Task HandleMatchCompletedAsync_DelegatesToBracketService()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();

        mockBracketService
            .Setup(s => s.UpdateMatchWinnerAsync(It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync(true);

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);

        // Act
        await strategy.HandleMatchCompletedAsync(10, 5);

        // Assert
        mockBracketService.Verify(s => s.UpdateMatchWinnerAsync(10, 5), Times.Once);
    }

    [Fact]
    public async Task ValidateConfigurationAsync_TournamentNotFound_ReturnsError()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);

        // Act
        var (isValid, errorMessage) = await strategy.ValidateConfigurationAsync(999);

        // Assert
        Assert.False(isValid);
        Assert.NotNull(errorMessage);
        Assert.Contains("Turnier nicht gefunden", errorMessage);
    }

    [Fact]
    public async Task ValidateConfigurationAsync_TooManyTeams_ReturnsError()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);

        var tournament = new Tournament
        {
            Name = "Test Tournament",
            Format = TournamentFormat.SingleElimination,
            StartDate = DateTime.Now,
            EndDate = DateTime.Now.AddDays(7),
            MaxTeams = 100
        };
        context.Tournaments.Add(tournament);

        // Füge zu viele Teams hinzu
        for (int i = 0; i < 65; i++)
        {
            context.Teams.Add(new Team { TeamName = $"Team {i}", Status = RegistrationStatus.Approved });
        }
        await context.SaveChangesAsync();

        // Act
        var (isValid, errorMessage) = await strategy.ValidateConfigurationAsync(tournament.Id);

        // Assert
        Assert.False(isValid);
        Assert.NotNull(errorMessage);
        Assert.Contains("Maximal 64 Teams", errorMessage);
    }
}
