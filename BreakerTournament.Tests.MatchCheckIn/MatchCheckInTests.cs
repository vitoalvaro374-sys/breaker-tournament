using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BreakerTournament.Data;
using BreakerTournament.Models;
using BreakerTournament.Services;

namespace BreakerTournament.Tests;

public class MatchCheckInTests
{
    private ApplicationDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private IMatchCheckInService CreateService(ApplicationDbContext context)
    {
        var logger = new Moq.Mock<ILogger<MatchCheckInService>>();
        return new MatchCheckInService(context, logger.Object);
    }

    private async Task<(Models.Match match, Team team1, Team team2)> SeedTestData(ApplicationDbContext context, DateTime? scheduledTime = null)
    {
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            RegistrationOpen = true,
            Status = TournamentStatus.InProgress,
            CreatedAt = DateTime.UtcNow
        };
        context.Tournaments.Add(tournament);

        var team1 = new Team
        {
            TeamName = "Team Alpha",
            Tag = "ALP",
            CaptainName = "Captain Alpha",
            CaptainEmail = "alpha@test.com",
            Status = RegistrationStatus.Approved,
            CreatedAt = DateTime.UtcNow
        };
        context.Teams.Add(team1);

        var team2 = new Team
        {
            TeamName = "Team Beta",
            Tag = "BTA",
            CaptainName = "Captain Beta",
            CaptainEmail = "beta@test.com",
            Status = RegistrationStatus.Approved,
            CreatedAt = DateTime.UtcNow
        };
        context.Teams.Add(team2);

        await context.SaveChangesAsync();

        var match = new Match
        {
            TournamentId = tournament.Id,
            Round = "Viertelfinale",
            Team1Id = team1.Id,
            Team2Id = team2.Id,
            ScheduledTime = scheduledTime ?? DateTime.UtcNow.AddMinutes(10),
            Status = MatchStatus.Scheduled,
            BestOf = 3,
            CreatedAt = DateTime.UtcNow
        };
        context.Matches.Add(match);
        await context.SaveChangesAsync();

        return (match, team1, team2);
    }

    [Fact]
    public async Task CheckInTeam_Success_WithinWindow()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        var (match, team1, team2) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(10));

        // Act
        var result = await service.CheckInTeamAsync(match.Id, team1.Id, "TestUser");

        // Assert
        Assert.True(result.Success);
        Assert.Equal(MatchCheckInStatus.CheckedIn, result.Status);
        
        var checkIn = await context.Set<MatchCheckIn>()
            .FirstOrDefaultAsync(c => c.MatchId == match.Id && c.TeamId == team1.Id);
        Assert.NotNull(checkIn);
        Assert.Equal(MatchCheckInStatus.CheckedIn, checkIn.Status);
        Assert.NotNull(checkIn.CheckedInAt);
        Assert.Equal("TestUser", checkIn.CheckedInBy);
    }

    [Fact]
    public async Task CheckInTeam_BeforeWindow_Rejected()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        // Match startet in 60 Minuten (Check-in öffnet in 30 Minuten)
        var (match, team1, team2) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(60));

        // Act
        var result = await service.CheckInTeamAsync(match.Id, team1.Id);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("öffnet erst", result.ErrorMessage);
        
        var checkIn = await context.Set<MatchCheckIn>()
            .FirstOrDefaultAsync(c => c.MatchId == match.Id && c.TeamId == team1.Id);
        Assert.Null(checkIn);
    }

    [Fact]
    public async Task CheckInTeam_AfterWindow_Rejected()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        // Match startete vor 10 Minuten (Check-in-Fenster geschlossen nach 5 Minuten)
        var (match, team1, team2) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(-10));

        // Act
        var result = await service.CheckInTeamAsync(match.Id, team1.Id);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("abgelaufen", result.ErrorMessage);
    }

    [Fact]
    public async Task CheckInTeam_Late_AfterMatchStart()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        // Match startete vor 2 Minuten (noch innerhalb des 5-Minuten-Fensters)
        var (match, team1, team2) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(-2));

        // Act
        var result = await service.CheckInTeamAsync(match.Id, team1.Id);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(MatchCheckInStatus.Late, result.Status);
        Assert.Contains("verspätet", result.ErrorMessage);
        
        var checkIn = await context.Set<MatchCheckIn>()
            .FirstOrDefaultAsync(c => c.MatchId == match.Id && c.TeamId == team1.Id);
        Assert.NotNull(checkIn);
        Assert.Equal(MatchCheckInStatus.Late, checkIn.Status);
    }

    [Fact]
    public async Task CheckInTeam_DuplicateCheckIn_Rejected()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        var (match, team1, team2) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(10));

        // Act - Erstes Check-in
        var result1 = await service.CheckInTeamAsync(match.Id, team1.Id, "User1");
        Assert.True(result1.Success);

        // Act - Zweites Check-in (Duplikat)
        var result2 = await service.CheckInTeamAsync(match.Id, team1.Id, "User1");

        // Assert
        Assert.False(result2.Success);
        Assert.Contains("bereits eingecheckt", result2.ErrorMessage);
    }

    [Fact]
    public async Task CheckInTeam_WrongTeam_Rejected()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        var (match, team1, team2) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(10));
        
        // Erstelle ein drittes Team, das nicht am Match teilnimmt
        var team3 = new Team
        {
            TeamName = "Team Gamma",
            Tag = "GAM",
            CaptainName = "Captain Gamma",
            CaptainEmail = "gamma@test.com",
            Status = RegistrationStatus.Approved,
            CreatedAt = DateTime.UtcNow
        };
        context.Teams.Add(team3);
        await context.SaveChangesAsync();

        // Act
        var result = await service.CheckInTeamAsync(match.Id, team3.Id);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("gehört nicht", result.ErrorMessage);
    }

    [Fact]
    public async Task CheckInTeam_CompletedMatch_Rejected()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        var (match, team1, team2) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(10));
        
        match.Status = MatchStatus.Completed;
        await context.SaveChangesAsync();

        // Act
        var result = await service.CheckInTeamAsync(match.Id, team1.Id);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("abgeschlossene", result.ErrorMessage);
    }

    [Fact]
    public async Task CheckInTeam_CancelledMatch_Rejected()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        var (match, team1, team2) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(10));
        
        match.Status = MatchStatus.Cancelled;
        await context.SaveChangesAsync();

        // Act
        var result = await service.CheckInTeamAsync(match.Id, team1.Id);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("abgesagte", result.ErrorMessage);
    }

    [Fact]
    public async Task CheckInTeam_PostponedMatchWithoutTime_Rejected()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        var (match, team1, team2) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(10));
        
        match.Status = MatchStatus.Postponed;
        match.ScheduledTime = null;
        await context.SaveChangesAsync();

        // Act
        var result = await service.CheckInTeamAsync(match.Id, team1.Id);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("verschobene", result.ErrorMessage);
    }

    [Fact]
    public async Task GetMatchReadiness_BothTeamsCheckedIn_ReturnsTrue()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        var (match, team1, team2) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(10));

        // Act - Beide Teams checken ein
        await service.CheckInTeamAsync(match.Id, team1.Id);
        await service.CheckInTeamAsync(match.Id, team2.Id);

        var readiness = await service.GetMatchReadinessAsync(match.Id);

        // Assert
        Assert.True(readiness.BothTeamsReady);
        Assert.Equal(2, readiness.CheckIns.Count);
        Assert.All(readiness.CheckIns, c => Assert.Equal(MatchCheckInStatus.CheckedIn, c.Status));
    }

    [Fact]
    public async Task GetMatchReadiness_OnlyOneTeam_ReturnsFalse()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        var (match, team1, team2) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(10));

        // Act - Nur ein Team checkt ein
        await service.CheckInTeamAsync(match.Id, team1.Id);

        var readiness = await service.GetMatchReadinessAsync(match.Id);

        // Assert
        Assert.False(readiness.BothTeamsReady);
        Assert.Single(readiness.CheckIns);
    }

    [Fact]
    public async Task GetCheckInWindow_MatchWithTime_ReturnsValidWindow()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        var scheduledTime = DateTime.UtcNow.AddHours(1);
        var (match, team1, team2) = await SeedTestData(context, scheduledTime);

        // Act
        var window = service.GetCheckInWindow(match);

        // Assert
        Assert.NotNull(window.StartTime);
        Assert.NotNull(window.EndTime);
        Assert.Equal(scheduledTime.AddMinutes(-30), window.StartTime.Value);
        Assert.Equal(scheduledTime.AddMinutes(5), window.EndTime.Value);
    }

    [Fact]
    public async Task GetCheckInWindow_MatchWithoutTime_ReturnsNull()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = CreateService(context);
        var (match, team1, team2) = await SeedTestData(context, null);

        // Act
        var window = service.GetCheckInWindow(match);

        // Assert
        Assert.Null(window.StartTime);
        Assert.Null(window.EndTime);
    }
}
