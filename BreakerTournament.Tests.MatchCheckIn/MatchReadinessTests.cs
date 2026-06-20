using BreakerTournament.Data;
using BreakerTournament.Models;
using BreakerTournament.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xunit;

namespace BreakerTournament.Tests.MatchReadiness;

public class MatchReadinessTests
{
    private ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private MatchCheckInService CreateService(ApplicationDbContext context)
    {
        var logger = new Moq.Mock<ILogger<MatchCheckInService>>().Object;
        return new MatchCheckInService(context, logger);
    }

    private async Task<(Tournament tournament, Team team1, Team team2, Match match)> SeedTestData(
        ApplicationDbContext context,
        DateTime? scheduledTime = null,
        MatchStatus matchStatus = MatchStatus.Scheduled)
    {
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(30),
            MaxTeams = 16,
            Status = TournamentStatus.InProgress,
            RegistrationOpen = false,
            Description = "Test tournament"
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
            Status = matchStatus,
            Round = "Runde 1",
            BestOf = 3
        };

        context.Tournaments.Add(tournament);
        context.Teams.Add(team1);
        context.Teams.Add(team2);
        context.Matches.Add(match);
        await context.SaveChangesAsync();

        return (tournament, team1, team2, match);
    }

    [Fact]
    public async Task CheckInNotOpen_BeforeWindow_ReturnsCorrectStatus()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, _, _, match) = await SeedTestData(
            context, 
            scheduledTime: DateTime.UtcNow.AddHours(2)); // In 2 Stunden

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal(MatchReadinessStatus.CheckInNotOpen, info.Status);
        Assert.False(info.IsTeam1Ready);
        Assert.False(info.IsTeam2Ready);
        Assert.False(info.AreBothTeamsReady);
    }

    [Fact]
    public async Task WaitingForBothTeams_NoCheckIns_ReturnsCorrectStatus()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, _, _, match) = await SeedTestData(
            context,
            scheduledTime: DateTime.UtcNow.AddMinutes(15)); // In 15 Minuten - Fenster offen

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal(MatchReadinessStatus.WaitingForBothTeams, info.Status);
        Assert.False(info.IsTeam1Ready);
        Assert.False(info.IsTeam2Ready);
        Assert.False(info.AreBothTeamsReady);
        Assert.True(info.IsCheckInWindowOpen);
    }

    [Fact]
    public async Task Team1Ready_OnlyTeam1CheckedIn_ReturnsCorrectStatus()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(
            context,
            scheduledTime: DateTime.UtcNow.AddMinutes(15));

        // Team 1 checkt ein
        await service.CheckInTeamAsync(match.Id, team1.Id, "Admin");

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal(MatchReadinessStatus.Team1Ready, info.Status);
        Assert.True(info.IsTeam1Ready);
        Assert.False(info.IsTeam2Ready);
        Assert.False(info.AreBothTeamsReady);
    }

    [Fact]
    public async Task Team2Ready_OnlyTeam2CheckedIn_ReturnsCorrectStatus()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, _, team2, match) = await SeedTestData(
            context,
            scheduledTime: DateTime.UtcNow.AddMinutes(15));

        // Team 2 checkt ein
        await service.CheckInTeamAsync(match.Id, team2.Id, "Admin");

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal(MatchReadinessStatus.Team2Ready, info.Status);
        Assert.False(info.IsTeam1Ready);
        Assert.True(info.IsTeam2Ready);
        Assert.False(info.AreBothTeamsReady);
    }

    [Fact]
    public async Task BothTeamsReady_BothCheckedIn_ReturnsCorrectStatus()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, team2, match) = await SeedTestData(
            context,
            scheduledTime: DateTime.UtcNow.AddMinutes(15));

        // Beide Teams checken ein
        await service.CheckInTeamAsync(match.Id, team1.Id, "Admin");
        await service.CheckInTeamAsync(match.Id, team2.Id, "Admin");

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal(MatchReadinessStatus.BothTeamsReady, info.Status);
        Assert.True(info.IsTeam1Ready);
        Assert.True(info.IsTeam2Ready);
        Assert.True(info.AreBothTeamsReady);
    }

    [Fact]
    public async Task Team1Late_Team1CheckedInAfterStart_ReturnsCorrectStatus()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(
            context,
            scheduledTime: DateTime.UtcNow.AddMinutes(-5)); // Vor 5 Minuten gestartet

        // Team 1 checkt verspätet ein
        await service.CheckInTeamAsync(match.Id, team1.Id, "Admin");

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal(MatchReadinessStatus.Team1Late, info.Status);
        Assert.True(info.IsTeam1Ready);
        Assert.False(info.IsTeam2Ready);
        Assert.Equal(MatchCheckInStatus.Late, info.Team1CheckIn?.Status);
    }

    [Fact]
    public async Task Team2Late_Team2CheckedInAfterStart_ReturnsCorrectStatus()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, _, team2, match) = await SeedTestData(
            context,
            scheduledTime: DateTime.UtcNow.AddMinutes(-5));

        // Team 2 checkt verspätet ein
        await service.CheckInTeamAsync(match.Id, team2.Id, "Admin");

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal(MatchReadinessStatus.Team2Late, info.Status);
        Assert.False(info.IsTeam1Ready);
        Assert.True(info.IsTeam2Ready);
        Assert.Equal(MatchCheckInStatus.Late, info.Team2CheckIn?.Status);
    }

    [Fact]
    public async Task RequiresManualReview_WindowExpiredOneTeamMissing_ReturnsCorrectStatus()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(
            context,
            scheduledTime: DateTime.UtcNow.AddMinutes(-10)); // Vor 10 Minuten - Fenster abgelaufen

        // Nur Team 1 hat eingecheckt
        await service.CheckInTeamAsync(match.Id, team1.Id, "Admin");

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal(MatchReadinessStatus.RequiresManualReview, info.Status);
        Assert.True(info.IsTeam1Ready);
        Assert.False(info.IsTeam2Ready);
        Assert.True(info.IsCheckInWindowExpired);
    }

    [Fact]
    public async Task MatchCompleted_CompletedStatus_ReturnsCorrectStatus()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, _, _, match) = await SeedTestData(
            context,
            scheduledTime: DateTime.UtcNow.AddHours(-2),
            matchStatus: MatchStatus.Completed);

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal(MatchReadinessStatus.MatchCompleted, info.Status);
    }

    [Fact]
    public async Task MatchCancelled_CancelledStatus_ReturnsCorrectStatus()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, _, _, match) = await SeedTestData(
            context,
            matchStatus: MatchStatus.Cancelled);

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal(MatchReadinessStatus.MatchCancelled, info.Status);
    }

    [Fact]
    public async Task MatchPostponed_PostponedStatus_ReturnsCorrectStatus()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, _, _, match) = await SeedTestData(
            context,
            matchStatus: MatchStatus.Postponed);

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal(MatchReadinessStatus.MatchPostponed, info.Status);
    }

    [Fact]
    public async Task ReadinessInfo_HasCorrectBadgeClass_ForBothTeamsReady()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, team2, match) = await SeedTestData(
            context,
            scheduledTime: DateTime.UtcNow.AddMinutes(15));

        await service.CheckInTeamAsync(match.Id, team1.Id, "Admin");
        await service.CheckInTeamAsync(match.Id, team2.Id, "Admin");

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal("bg-success", info.BadgeClass);
        Assert.Contains("check", info.Icon.ToLower());
    }

    [Fact]
    public async Task ReadinessInfo_HasCorrectBadgeClass_ForManualReview()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, _, match) = await SeedTestData(
            context,
            scheduledTime: DateTime.UtcNow.AddMinutes(-10));

        await service.CheckInTeamAsync(match.Id, team1.Id, "Admin");

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal("bg-danger", info.BadgeClass);
        Assert.Contains("exclamation", info.Icon.ToLower());
    }

    [Fact]
    public async Task ReadinessInfo_StatusDescription_InGerman()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var (_, team1, team2, match) = await SeedTestData(
            context,
            scheduledTime: DateTime.UtcNow.AddMinutes(15));

        await service.CheckInTeamAsync(match.Id, team1.Id, "Admin");
        await service.CheckInTeamAsync(match.Id, team2.Id, "Admin");

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.Equal("Beide Teams bereit", info.StatusDescription);
        // Prüfe, dass Text deutsch ist
        Assert.DoesNotContain("ready", info.StatusDescription.ToLower());
        Assert.DoesNotContain("waiting", info.StatusDescription.ToLower());
    }

    [Fact]
    public async Task CheckInWindowCalculation_CorrectTimes()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = CreateService(context);
        var scheduledTime = DateTime.UtcNow.AddHours(1);
        var (_, _, _, match) = await SeedTestData(context, scheduledTime: scheduledTime);

        // Act
        var info = await service.GetMatchReadinessInfoAsync(match);

        // Assert
        Assert.NotNull(info.CheckInOpensAt);
        Assert.NotNull(info.CheckInClosesAt);
        
        // Check-in öffnet 30 Minuten vor Match
        var expectedOpen = scheduledTime.AddMinutes(-30);
        Assert.Equal(expectedOpen, info.CheckInOpensAt.Value, TimeSpan.FromSeconds(1));
        
        // Check-in schließt 5 Minuten nach Match
        var expectedClose = scheduledTime.AddMinutes(5);
        Assert.Equal(expectedClose, info.CheckInClosesAt.Value, TimeSpan.FromSeconds(1));
    }
}
