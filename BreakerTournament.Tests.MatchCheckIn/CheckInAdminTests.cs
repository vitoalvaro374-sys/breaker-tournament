using BreakerTournament.Controllers;
using BreakerTournament.Data;
using BreakerTournament.Models;
using BreakerTournament.Services;
using BreakerTournament.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using System.Security.Claims;
using Xunit;

namespace BreakerTournament.Tests.Admin;

public class CheckInAdminTests
{
    private ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private AdminController CreateController(
        ApplicationDbContext context,
        bool isAdministrator = true,
        bool isModerator = false)
    {
        var userStore = new Mock<IUserStore<ApplicationUser>>();
        var userManagerMock = new Mock<UserManager<ApplicationUser>>(
            userStore.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        
        var contextAccessor = new Mock<IHttpContextAccessor>();
        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>();
        
        var signInManagerMock = new Mock<SignInManager<ApplicationUser>>(
            userManagerMock.Object,
            contextAccessor.Object,
            claimsFactory.Object,
            null!, null!, null!, null!);

        var teamService = new Mock<ITeamService>();
        var bracketService = new Mock<ITournamentBracketService>();
        var auditService = new Mock<IAuditService>();
        var logger = new Mock<ILogger<AdminController>>();
        var emailService = new Mock<IEmailService>();
        var discordService = new Mock<IDiscordNotificationService>();
        
        var checkInService = new MatchCheckInService(context, Mock.Of<ILogger<MatchCheckInService>>());
        var tokenService = new CheckInTokenService(context, Mock.Of<ILogger<CheckInTokenService>>());

        var controller = new AdminController(
            context,
            teamService.Object,
            bracketService.Object,
            userManagerMock.Object,
            signInManagerMock.Object,
            auditService.Object,
            logger.Object,
            checkInService,
            tokenService,
            emailService.Object,
            discordService.Object);

        // Setup User Claims
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, "test@example.com"),
            new Claim(ClaimTypes.NameIdentifier, "test-user-id")
        };

        if (isAdministrator)
        {
            claims.Add(new Claim(ClaimTypes.Role, "Administrator"));
        }

        if (isModerator)
        {
            claims.Add(new Claim(ClaimTypes.Role, "Moderator"));
        }

        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var principal = new ClaimsPrincipal(identity);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };

        controller.TempData = new TempDataDictionary(
            controller.HttpContext,
            Mock.Of<ITempDataProvider>());

        return controller;
    }

    private async Task<(Tournament tournament, Team team1, Team team2, Models.Match match)> SeedTestData(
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
            Description = "Test"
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

        var match = new Models.Match
        {
            TournamentId = 1,
            Team1Id = 1,
            Team2Id = 2,
            ScheduledTime = scheduledTime ?? DateTime.UtcNow.AddHours(1),
            Status = MatchStatus.Scheduled,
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
    public async Task CheckIns_Administrator_CanAccess()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        await SeedTestData(context);
        var controller = CreateController(context, isAdministrator: true);

        // Act
        var result = await controller.CheckIns(null, null, null, null, null, false);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<CheckInsOverviewViewModel>(viewResult.Model);
        Assert.NotNull(model);
    }

    [Fact]
    public async Task CheckIns_Moderator_CanAccess()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        await SeedTestData(context);
        var controller = CreateController(context, isAdministrator: false, isModerator: true);

        // Act
        var result = await controller.CheckIns(null, null, null, null, null, false);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<CheckInsOverviewViewModel>(viewResult.Model);
        Assert.NotNull(model);
    }

    [Fact]
    public async Task CheckInDetail_ValidMatch_ReturnsView()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (_, _, _, match) = await SeedTestData(context);
        var controller = CreateController(context);

        // Act
        var result = await controller.CheckInDetail(match.Id);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<CheckInAdminDetailViewModel>(viewResult.Model);
        Assert.Equal(match.Id, model.MatchId);
    }

    [Fact]
    public async Task CheckInDetail_InvalidMatch_RedirectsWithError()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var controller = CreateController(context);

        // Act
        var result = await controller.CheckInDetail(999);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(AdminController.CheckIns), redirectResult.ActionName);
        Assert.Equal("Match nicht gefunden.", controller.TempData["Error"]);
    }

    [Fact]
    public async Task ManualCheckIn_Moderator_CanCheckIn()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (_, team1, _, match) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(15));
        var controller = CreateController(context, isAdministrator: false, isModerator: true);

        // Act
        var result = await controller.ManualCheckIn(match.Id, team1.Id, "Manueller Check-in", false);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(AdminController.CheckInDetail), redirectResult.ActionName);
        
        // Verify check-in was created
        var checkIn = await context.MatchCheckIns
            .FirstOrDefaultAsync(c => c.MatchId == match.Id && c.TeamId == team1.Id);
        Assert.NotNull(checkIn);
        Assert.Equal(MatchCheckInStatus.CheckedIn, checkIn.Status);
    }

    [Fact]
    public async Task ManualCheckIn_MarkAsLate_CreatesLateCheckIn()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (_, team1, _, match) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(-5));
        var controller = CreateController(context);

        // Act
        var result = await controller.ManualCheckIn(match.Id, team1.Id, "Verspäteter Check-in", true);

        // Assert
        var checkIn = await context.MatchCheckIns
            .FirstOrDefaultAsync(c => c.MatchId == match.Id && c.TeamId == team1.Id);
        Assert.NotNull(checkIn);
        Assert.Equal(MatchCheckInStatus.Late, checkIn.Status);
    }

    [Fact]
    public async Task ResetCheckIn_Moderator_CanReset()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (_, team1, _, match) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(15));
        var controller = CreateController(context, isAdministrator: false, isModerator: true);

        // First, create a check-in
        await controller.ManualCheckIn(match.Id, team1.Id, "Test", false);

        // Act
        var result = await controller.ResetCheckIn(match.Id, team1.Id, "Test reset");

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        
        // Verify check-in was removed
        var checkIn = await context.MatchCheckIns
            .FirstOrDefaultAsync(c => c.MatchId == match.Id && c.TeamId == team1.Id);
        Assert.Null(checkIn);
    }

    [Fact]
    public async Task ResetCheckIn_WithoutReason_ReturnsError()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (_, team1, _, match) = await SeedTestData(context);
        var controller = CreateController(context);

        // Act
        var result = await controller.ResetCheckIn(match.Id, team1.Id, "");

        // Assert
        Assert.Equal("Begründung ist erforderlich.", controller.TempData["Error"]);
    }

    [Fact]
    public async Task RevokeToken_Administrator_CanRevoke()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (_, team1, _, match) = await SeedTestData(context, DateTime.UtcNow.AddHours(1));
        var controller = CreateController(context, isAdministrator: true);

        // First, generate a token
        var tokenService = new CheckInTokenService(context, Mock.Of<ILogger<CheckInTokenService>>());
        await tokenService.GenerateTokenAsync(match.Id, team1.Id, match.ScheduledTime!.Value);

        // Act
        var result = await controller.RevokeToken(match.Id, team1.Id);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        
        // Verify token was revoked
        var token = await context.MatchCheckInTokens
            .FirstOrDefaultAsync(t => t.MatchId == match.Id && t.TeamId == team1.Id);
        Assert.NotNull(token);
        Assert.True(token.IsRevoked);
    }

    [Fact]
    public async Task GenerateToken_Administrator_CreatesToken()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (_, team1, _, match) = await SeedTestData(context, DateTime.UtcNow.AddHours(1));
        var controller = CreateController(context, isAdministrator: true);

        // Act
        var result = await controller.GenerateToken(match.Id, team1.Id);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        
        // Verify token was created
        var token = await context.MatchCheckInTokens
            .FirstOrDefaultAsync(t => t.MatchId == match.Id && t.TeamId == team1.Id);
        Assert.NotNull(token);
        Assert.False(token.IsRevoked);
        Assert.NotNull(controller.TempData["GeneratedToken"]);
    }

    [Fact]
    public async Task DefaultWin_Administrator_CanAccess()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (_, _, _, match) = await SeedTestData(context);
        var controller = CreateController(context, isAdministrator: true);

        // Act
        var result = await controller.DefaultWin(match.Id);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DefaultWinViewModel>(viewResult.Model);
        Assert.Equal(match.Id, model.MatchId);
    }

    [Fact]
    public async Task ConfirmDefaultWin_Administrator_SetsWinner()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (_, team1, team2, match) = await SeedTestData(context);
        var controller = CreateController(context, isAdministrator: true);

        // Act
        var result = await controller.ConfirmDefaultWin(match.Id, team1.Id, "Team 2 did not show up");

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        
        // Verify match was updated
        var updatedMatch = await context.Matches.FindAsync(match.Id);
        Assert.NotNull(updatedMatch);
        Assert.Equal(MatchStatus.Completed, updatedMatch.Status);
        Assert.Equal(team1.Id, updatedMatch.WinnerTeamId);
        Assert.Equal(2, updatedMatch.Team1Score); // BO3 winner score
        Assert.Equal(0, updatedMatch.Team2Score);
    }

    [Fact]
    public async Task ConfirmDefaultWin_InvalidWinner_ReturnsError()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (_, team1, team2, match) = await SeedTestData(context);
        var controller = CreateController(context, isAdministrator: true);

        // Act - Try to set a team that's not in the match
        var result = await controller.ConfirmDefaultWin(match.Id, 999, "Invalid team");

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Ungültiges Gewinner-Team.", controller.TempData["Error"]);
    }

    [Fact]
    public async Task ConfirmDefaultWin_WithoutReason_ReturnsError()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (_, team1, _, match) = await SeedTestData(context);
        var controller = CreateController(context, isAdministrator: true);

        // Act
        var result = await controller.ConfirmDefaultWin(match.Id, team1.Id, "");

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Begründung ist erforderlich.", controller.TempData["Error"]);
    }

    [Fact]
    public async Task ConfirmDefaultWin_CompletedMatch_ReturnsError()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (_, team1, team2, match) = await SeedTestData(context);
        match.Status = MatchStatus.Completed;
        await context.SaveChangesAsync();
        
        var controller = CreateController(context, isAdministrator: true);

        // Act
        var result = await controller.DefaultWin(match.Id);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Match ist bereits abgeschlossen.", controller.TempData["Error"]);
    }

    [Fact]
    public async Task CheckInOverview_FiltersCorrectly()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var (tournament, team1, team2, match) = await SeedTestData(context, DateTime.UtcNow.AddMinutes(15));

        // Create a second match
        var match2 = new Models.Match
        {
            TournamentId = tournament.Id,
            Team1Id = team1.Id,
            Team2Id = team2.Id,
            ScheduledTime = DateTime.UtcNow.AddDays(1),
            Status = MatchStatus.Scheduled,
            Round = "Finale",
            BestOf = 5
        };
        context.Matches.Add(match2);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act - Filter by round
        var result = await controller.CheckIns(null, null, "Finale", null, null, false);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<CheckInsOverviewViewModel>(viewResult.Model);
        Assert.Single(model.CheckIns);
        Assert.Equal("Finale", model.CheckIns.First().Round);
    }
}
