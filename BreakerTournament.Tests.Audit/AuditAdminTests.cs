using Xunit;
using Moq;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using BreakerTournament.Controllers;
using BreakerTournament.Data;
using BreakerTournament.Models;
using BreakerTournament.Services;
using BreakerTournament.ViewModels;
using Match = BreakerTournament.Models.Match;

namespace BreakerTournament.Tests.Audit;

public class AuditAdminTests
{
    private ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private AdminController CreateAdminController(
        ApplicationDbContext context,
        string userId = "admin1",
        string userName = "AdminUser",
        string role = "Administrator")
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

        httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("127.0.0.1");

        var mockTeamService = new Mock<ITeamService>();
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockUserManager = new Mock<UserManager<ApplicationUser>>(
            Mock.Of<IUserStore<ApplicationUser>>(), null, null, null, null, null, null, null, null);
        var mockSignInManager = new Mock<SignInManager<ApplicationUser>>(
            mockUserManager.Object,
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IUserClaimsPrincipalFactory<ApplicationUser>>(),
            null, null, null, null);
        var mockLogger = new Mock<ILogger<AdminController>>();
        var mockCheckInService = new Mock<IMatchCheckInService>();
        var mockTokenService = new Mock<ICheckInTokenService>();
        var mockEmailService = new Mock<IEmailService>();
        var mockDiscordService = new Mock<IDiscordNotificationService>();

        var httpContextAccessor = new Mock<IHttpContextAccessor>();
        httpContextAccessor.Setup(a => a.HttpContext).Returns(httpContext);

        var auditService = new AuditService(context, httpContextAccessor.Object);

        var controller = new AdminController(
            context,
            mockTeamService.Object,
            mockBracketService.Object,
            mockUserManager.Object,
            mockSignInManager.Object,
            auditService,
            mockLogger.Object,
            mockCheckInService.Object,
            mockTokenService.Object,
            mockEmailService.Object,
            mockDiscordService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            }
        };

        return controller;
    }

    [Fact]
    public async Task ManualCheckIn_CreatesAuditEntry()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var controller = CreateAdminController(context);

        var tournament = new Tournament { Id = 1, Name = "Test Tournament", StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddDays(7), MaxTeams = 16 };
        var team = new Team { Id = 1, TeamName = "TestTeam", Tag = "TT" };
        var match = new Match { Id = 1, TournamentId = 1, Team1Id = 1, Team2Id = 2, ScheduledTime = DateTime.UtcNow.AddHours(1) };

        context.Tournaments.Add(tournament);
        context.Teams.Add(team);
        context.Matches.Add(match);
        await context.SaveChangesAsync();

        var mockCheckInService = new Mock<IMatchCheckInService>();
        mockCheckInService.Setup(s => s.IsTeamInMatchAsync(1, 1)).ReturnsAsync(true);
        mockCheckInService.Setup(s => s.CheckInTeamAsync(1, 1, It.IsAny<string>()))
            .ReturnsAsync((true, null, MatchCheckInStatus.CheckedIn));

        // Act
        await controller.ManualCheckIn(1, 1, "Test notes", false);

        // Assert
        var auditEntry = await context.AuditLogs.FirstOrDefaultAsync(a => a.Action == "ManualCheckIn");
        Assert.NotNull(auditEntry);
        Assert.Equal("MatchCheckIn", auditEntry.Entity);
        Assert.Equal(1, auditEntry.EntityId);
        Assert.Contains("TestTeam", auditEntry.Details);
    }

    [Fact]
    public async Task ResetCheckIn_CreatesAuditEntry()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var controller = CreateAdminController(context);

        var team = new Team { Id = 1, TeamName = "TestTeam", Tag = "TT" };
        var checkIn = new MatchCheckIn
        {
            Id = 1,
            MatchId = 1,
            TeamId = 1,
            Status = MatchCheckInStatus.CheckedIn,
            CheckedInAt = DateTime.UtcNow
        };

        context.Teams.Add(team);
        context.MatchCheckIns.Add(checkIn);
        await context.SaveChangesAsync();

        // Act
        await controller.ResetCheckIn(1, 1, "Testing reset");

        // Assert
        var auditEntry = await context.AuditLogs.FirstOrDefaultAsync(a => a.Action == "ResetCheckIn");
        Assert.NotNull(auditEntry);
        Assert.Equal("MatchCheckIn", auditEntry.Entity);
        Assert.Contains("Testing reset", auditEntry.Details);
    }

    [Fact]
    public async Task RevokeToken_CreatesAuditEntry_NoTokenInDetails()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var controller = CreateAdminController(context);

        var team = new Team { Id = 1, TeamName = "TestTeam", Tag = "TT" };
        var token = new MatchCheckInToken
        {
            Id = 1,
            MatchId = 1,
            TeamId = 1,
            TokenHash = "hash123",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            IsRevoked = false
        };

        context.Teams.Add(team);
        context.MatchCheckInTokens.Add(token);
        await context.SaveChangesAsync();

        // Act
        await controller.RevokeToken(1, 1);

        // Assert
        var auditEntry = await context.AuditLogs.FirstOrDefaultAsync(a => a.Action == "RevokeToken");
        Assert.NotNull(auditEntry);
        Assert.Equal("MatchCheckInToken", auditEntry.Entity);
        Assert.Contains("TestTeam", auditEntry.Details);
        Assert.DoesNotContain("hash123", auditEntry.Details ?? ""); // Kein Token-Hash im Log
    }

    [Fact]
    public async Task GenerateToken_CreatesAuditEntry_NoPlaintextToken()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var controller = CreateAdminController(context);

        var team = new Team { Id = 1, TeamName = "TestTeam", Tag = "TT" };
        var match = new Match { Id = 1, TournamentId = 1, Team1Id = 1, Team2Id = 2, ScheduledTime = DateTime.UtcNow.AddHours(1) };

        context.Teams.Add(team);
        context.Matches.Add(match);
        await context.SaveChangesAsync();

        var mockTokenService = new Mock<ICheckInTokenService>();
        var fakeToken = new MatchCheckInToken
        {
            Id = 1,
            MatchId = 1,
            TeamId = 1,
            TokenHash = "fakehash",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddHours(1)
        };
        mockTokenService.Setup(s => s.GenerateTokenAsync(1, 1, It.IsAny<DateTime>(), default))
            .ReturnsAsync(("abc123def456ghi789", fakeToken));

        // Act
        await controller.GenerateToken(1, 1);

        // Assert
        var auditEntry = await context.AuditLogs.FirstOrDefaultAsync(a => a.Action == "GenerateToken");
        Assert.NotNull(auditEntry);
        Assert.DoesNotContain("abc123def456ghi789", auditEntry.Details ?? ""); // Kein Plain-Token im Log
        Assert.Contains("TestTeam", auditEntry.Details);
    }

    [Fact]
    public async Task DefaultWin_CreatesAuditEntry_WithReasonAndScore()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var controller = CreateAdminController(context);

        var team1 = new Team { Id = 1, TeamName = "Winner", Tag = "W" };
        var team2 = new Team { Id = 2, TeamName = "Loser", Tag = "L" };
        var match = new Match
        {
            Id = 1,
            TournamentId = 1,
            Team1Id = 1,
            Team2Id = 2,
            BestOf = 3,
            Status = MatchStatus.Scheduled
        };

        context.Teams.AddRange(team1, team2);
        context.Matches.Add(match);
        await context.SaveChangesAsync();

        // Act
        await controller.ConfirmDefaultWin(1, 1, "Team 2 disqualified");

        // Assert
        var auditEntry = await context.AuditLogs.FirstOrDefaultAsync(a => a.Action == "DefaultWin");
        Assert.NotNull(auditEntry);
        Assert.Equal("Match", auditEntry.Entity);
        Assert.Equal(1, auditEntry.EntityId);
        Assert.Contains("Winner", auditEntry.Details);
        Assert.Contains("Team 2 disqualified", auditEntry.Details);
        Assert.Contains("2-0", auditEntry.Details); // Score logged
    }

    [Fact]
    public async Task MarkForReview_CreatesAuditEntry()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var controller = CreateAdminController(context);

        var match = new Match { Id = 1, TournamentId = 1, Team1Id = 1, Team2Id = 2 };
        context.Matches.Add(match);
        await context.SaveChangesAsync();

        // Act
        await controller.MarkMatchForReview(1, "Suspicious result");

        // Assert
        var auditEntry = await context.AuditLogs.FirstOrDefaultAsync(a => a.Action == "MarkForReview");
        Assert.NotNull(auditEntry);
        Assert.Equal("Match", auditEntry.Entity);
        Assert.Contains("Suspicious result", auditEntry.Details);
    }

    [Fact]
    public async Task AuditLogs_Administrator_CanViewAll()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var controller = CreateAdminController(context, role: "Administrator");

        context.AuditLogs.AddRange(
            new AuditLog { Action = "Action1", Entity = "Entity1", Timestamp = DateTime.UtcNow },
            new AuditLog { Action = "Action2", Entity = "Entity2", Timestamp = DateTime.UtcNow }
        );
        await context.SaveChangesAsync();

        // Act
        var result = await controller.AuditLogs(null, null, null, null, null, null, null, 1, 50);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<AuditLogViewModel>(viewResult.Model);
        Assert.Equal(2, model.TotalEntries);
    }

    [Fact]
    public async Task AuditLogs_Moderator_CanViewCheckInEntries()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var controller = CreateAdminController(context, role: "Moderator");

        context.AuditLogs.AddRange(
            new AuditLog { Action = "ManualCheckIn", Entity = "MatchCheckIn", Timestamp = DateTime.UtcNow },
            new AuditLog { Action = "DeleteTournament", Entity = "Tournament", Timestamp = DateTime.UtcNow }
        );
        await context.SaveChangesAsync();

        // Act
        var result = await controller.AuditLogs(null, null, null, null, null, null, null, 1, 50);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<AuditLogViewModel>(viewResult.Model);
        Assert.True(model.TotalEntries >= 1); // Moderator sieht mindestens Check-In-Eintrag
    }

    [Fact]
    public async Task AuditLogs_FiltersCorrectly_ByAction()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var controller = CreateAdminController(context, role: "Administrator");

        context.AuditLogs.AddRange(
            new AuditLog { Action = "ManualCheckIn", Entity = "MatchCheckIn", Timestamp = DateTime.UtcNow },
            new AuditLog { Action = "ResetCheckIn", Entity = "MatchCheckIn", Timestamp = DateTime.UtcNow },
            new AuditLog { Action = "GenerateToken", Entity = "MatchCheckInToken", Timestamp = DateTime.UtcNow }
        );
        await context.SaveChangesAsync();

        // Act
        var result = await controller.AuditLogs(null, null, null, null, "ManualCheckIn", null, null, 1, 50);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<AuditLogViewModel>(viewResult.Model);
        Assert.Equal(1, model.TotalEntries);
        Assert.All(model.Entries, e => Assert.Equal("ManualCheckIn", e.Action));
    }

    [Fact]
    public async Task AuditLogs_FiltersCorrectly_ByDateRange()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var controller = CreateAdminController(context, role: "Administrator");

        var today = DateTime.UtcNow.Date;
        var yesterday = today.AddDays(-1);
        var tomorrow = today.AddDays(1);

        context.AuditLogs.AddRange(
            new AuditLog { Action = "Action1", Entity = "Entity1", Timestamp = yesterday },
            new AuditLog { Action = "Action2", Entity = "Entity2", Timestamp = today },
            new AuditLog { Action = "Action3", Entity = "Entity3", Timestamp = tomorrow }
        );
        await context.SaveChangesAsync();

        // Act
        var result = await controller.AuditLogs(today, today, null, null, null, null, null, 1, 50);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<AuditLogViewModel>(viewResult.Model);
        Assert.Equal(1, model.TotalEntries); // Nur "today" sollte gefiltert werden
    }

    [Fact]
    public async Task AuditService_DoesNotLog_SensitiveData()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("192.168.1.100");
        
        var mockAccessor = new Mock<IHttpContextAccessor>();
        mockAccessor.Setup(a => a.HttpContext).Returns(httpContext);
        
        var service = new AuditService(context, mockAccessor.Object);

        var sensitiveDetails = "User token abc123def456ghi789jkl012mno345pqr678 sent email to john.doe@example.com with password=secret123";

        // Act
        await service.LogAsync("Action", "Entity", 1, sensitiveDetails);

        // Assert
        var entry = await context.AuditLogs.FirstOrDefaultAsync();
        Assert.NotNull(entry);
        Assert.DoesNotContain("abc123def456ghi789jkl012mno345pqr678", entry.Details); // Token entfernt
        Assert.DoesNotContain("john.doe@example.com", entry.Details); // E-Mail maskiert
        Assert.DoesNotContain("secret123", entry.Details); // Password redacted
        Assert.Contains("password=[REDACTED]", entry.Details);
    }
}
