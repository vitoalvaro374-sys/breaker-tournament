using BreakerTournament.Data;
using BreakerTournament.Models;
using BreakerTournament.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using MatchModel = BreakerTournament.Models.Match;

namespace BreakerTournament.Tests.TournamentFormats;

public class TournamentFormatServiceTests
{
    private ApplicationDbContext GetInMemoryDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task GetStrategyForTournament_SingleElimination_ReturnsStrategy()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();
        var mockServiceLogger = new Mock<ILogger<TournamentFormatService>>();

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);
        var strategies = new List<ITournamentFormatStrategy> { strategy };

        var service = new TournamentFormatService(context, strategies, mockServiceLogger.Object);

        // Act
        var result = service.GetStrategyForTournament(TournamentFormat.SingleElimination);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(TournamentFormat.SingleElimination, result.SupportedFormat);
    }

    [Fact]
    public async Task GetStrategyForTournament_UnsupportedFormat_ReturnsNull()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();
        var mockServiceLogger = new Mock<ILogger<TournamentFormatService>>();

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);
        var strategies = new List<ITournamentFormatStrategy> { strategy };

        var service = new TournamentFormatService(context, strategies, mockServiceLogger.Object);

        // Act
        var result = service.GetStrategyForTournament(TournamentFormat.DoubleElimination);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GenerateMatchesAsync_UnsupportedFormat_ReturnsControlledError()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();
        var mockServiceLogger = new Mock<ILogger<TournamentFormatService>>();

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);
        var strategies = new List<ITournamentFormatStrategy> { strategy };

        var service = new TournamentFormatService(context, strategies, mockServiceLogger.Object);

        // Erstelle Turnier mit nicht unterstütztem Format
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            Format = TournamentFormat.DoubleElimination,
            StartDate = DateTime.Now,
            EndDate = DateTime.Now.AddDays(7),
            MaxTeams = 16
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        // Act
        var result = await service.GenerateMatchesAsync(tournament.Id);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("derzeit noch nicht vollständig verfügbar", result.ErrorMessage);
        Assert.Null(result.Matches);
    }

    [Fact]
    public async Task HandleMatchCompletedAsync_UnsupportedFormat_ReturnsControlledError()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();
        var mockServiceLogger = new Mock<ILogger<TournamentFormatService>>();

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);
        var strategies = new List<ITournamentFormatStrategy> { strategy };

        var service = new TournamentFormatService(context, strategies, mockServiceLogger.Object);

        // Erstelle Turnier mit nicht unterstütztem Format
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            Format = TournamentFormat.GroupStage,
            StartDate = DateTime.Now,
            EndDate = DateTime.Now.AddDays(7),
            MaxTeams = 16
        };
        context.Tournaments.Add(tournament);

        var match = new MatchModel
        {
            Tournament = tournament,
            TournamentId = tournament.Id,
            Round = "Test",
            Team1Id = 1,
            Team2Id = 2
        };
        context.Matches.Add(match);
        await context.SaveChangesAsync();

        // Act
        var result = await service.HandleMatchCompletedAsync(match.Id, 1);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("derzeit noch nicht vollständig verfügbar", result.ErrorMessage);
    }

    [Fact]
    public void IsFormatSupported_SingleElimination_ReturnsTrue()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();
        var mockServiceLogger = new Mock<ILogger<TournamentFormatService>>();

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);
        var strategies = new List<ITournamentFormatStrategy> { strategy };

        var service = new TournamentFormatService(context, strategies, mockServiceLogger.Object);

        // Act
        var result = service.IsFormatSupported(TournamentFormat.SingleElimination);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsFormatSupported_DoubleElimination_ReturnsFalse()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();
        var mockServiceLogger = new Mock<ILogger<TournamentFormatService>>();

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);
        var strategies = new List<ITournamentFormatStrategy> { strategy };

        var service = new TournamentFormatService(context, strategies, mockServiceLogger.Object);

        // Act
        var result = service.IsFormatSupported(TournamentFormat.DoubleElimination);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void GetAvailableFormats_ReturnsSingleElimination()
    {
        // Arrange
        var context = GetInMemoryDbContext(Guid.NewGuid().ToString());
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockLogger = new Mock<ILogger<SingleEliminationStrategy>>();
        var mockServiceLogger = new Mock<ILogger<TournamentFormatService>>();

        var strategy = new SingleEliminationStrategy(context, mockBracketService.Object, mockLogger.Object);
        var strategies = new List<ITournamentFormatStrategy> { strategy };

        var service = new TournamentFormatService(context, strategies, mockServiceLogger.Object);

        // Act
        var formats = service.GetAvailableFormats().ToList();

        // Assert
        Assert.Single(formats);
        Assert.Contains(TournamentFormat.SingleElimination, formats);
    }
}
