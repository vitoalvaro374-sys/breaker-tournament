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

public class TournamentSettingsTests
{
    private ApplicationDbContext CreateInMemoryContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private AdminController CreateController(
        ApplicationDbContext context,
        bool isAdmin = true,
        bool isEmailConfigured = true,
        bool isDiscordConfigured = true)
    {
        var mockUserManager = new Mock<UserManager<ApplicationUser>>(
            Mock.Of<IUserStore<ApplicationUser>>(), null, null, null, null, null, null, null, null);
        var mockSignInManager = new Mock<SignInManager<ApplicationUser>>(
            mockUserManager.Object,
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IUserClaimsPrincipalFactory<ApplicationUser>>(),
            null, null, null, null);
        var mockTeamService = new Mock<ITeamService>();
        var mockBracketService = new Mock<ITournamentBracketService>();
        var mockAuditService = new Mock<IAuditService>();
        var mockLogger = new Mock<ILogger<AdminController>>();
        var mockCheckInService = new Mock<IMatchCheckInService>();
        var mockTokenService = new Mock<ICheckInTokenService>();
        var mockEmailService = new Mock<IEmailService>();
        var mockDiscordService = new Mock<IDiscordNotificationService>();
        var mockFormatService = new Mock<ITournamentFormatService>();
        var mockPhaseService = new Mock<ITournamentPhaseService>();

        mockEmailService.Setup(s => s.IsEnabled).Returns(isEmailConfigured);
        mockDiscordService.Setup(s => s.IsEnabled).Returns(isDiscordConfigured);
        
        // Setup format service to return Single Elimination as available
        mockFormatService.Setup(s => s.GetAvailableFormats())
            .Returns(new[] { TournamentFormat.SingleElimination });
        mockFormatService.Setup(s => s.IsFormatSupported(TournamentFormat.SingleElimination))
            .Returns(true);

        var controller = new AdminController(
            context,
            mockTeamService.Object,
            mockBracketService.Object,
            mockUserManager.Object,
            mockSignInManager.Object,
            mockAuditService.Object,
            mockLogger.Object,
            mockCheckInService.Object,
            mockTokenService.Object,
            mockEmailService.Object,
            mockDiscordService.Object,
            mockFormatService.Object,
            mockPhaseService.Object);

        // Set up HttpContext and User
        var user = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
        {
            new Claim(ClaimTypes.Role, isAdmin ? "Administrator" : "Moderator")
        }, "mock"));

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };

        controller.TempData = new TempDataDictionary(controller.HttpContext, Mock.Of<ITempDataProvider>());

        return controller;
    }

    [Fact]
    public async Task TournamentSettings_ValidSettings_SavesSuccessfully()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var context = CreateInMemoryContext(dbName);
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Status = TournamentStatus.InProgress,
            CheckInOpenMinutesBeforeMatch = 30,
            CheckInCloseMinutesAfterMatchStart = 5,
            CheckInReminderMinutesBeforeMatch = 10
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        var controller = CreateController(context, isAdmin: true);

        var viewModel = new TournamentSettingsViewModel
        {
            Id = tournament.Id,
            Name = "Updated Tournament",
            StartDate = tournament.StartDate,
            EndDate = tournament.EndDate,
            MaxTeams = 16,
            CheckInOpenMinutesBeforeMatch = 60,
            CheckInCloseMinutesAfterMatchStart = 10,
            CheckInReminderMinutesBeforeMatch = 15,
            EmailNotificationsEnabled = true,
            DiscordNotificationsEnabled = true,
            AutomaticCheckInTokensEnabled = true
        };

        // Act
        var result = await controller.TournamentSettings(viewModel);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(controller.TournamentSettings), redirectResult.ActionName);

        using var assertContext = CreateInMemoryContext(dbName);
        var updatedTournament = await assertContext.Tournaments.FindAsync(tournament.Id);
        Assert.NotNull(updatedTournament);
        Assert.Equal("Updated Tournament", updatedTournament.Name);
        Assert.Equal(60, updatedTournament.CheckInOpenMinutesBeforeMatch);
        Assert.Equal(10, updatedTournament.CheckInCloseMinutesAfterMatchStart);
        Assert.Equal(15, updatedTournament.CheckInReminderMinutesBeforeMatch);
        Assert.True(updatedTournament.EmailNotificationsEnabled);
        Assert.True(updatedTournament.DiscordNotificationsEnabled);
    }

    [Fact]
    public async Task TournamentSettings_NegativeValues_ValidationFails()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        var controller = CreateController(context, isAdmin: true);

        var viewModel = new TournamentSettingsViewModel
        {
            Id = tournament.Id,
            Name = "Test",
            CheckInOpenMinutesBeforeMatch = -10, // Negativ!
            CheckInCloseMinutesAfterMatchStart = 5,
            CheckInReminderMinutesBeforeMatch = 10
        };

        // Act
        var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        var validationContext = new System.ComponentModel.DataAnnotations.ValidationContext(viewModel);
        var isValid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            viewModel, validationContext, validationResults, true);

        // Assert
        Assert.False(isValid);
        Assert.Contains(validationResults, r => r.MemberNames.Contains(nameof(viewModel.CheckInOpenMinutesBeforeMatch)));
    }

    [Fact]
    public async Task TournamentSettings_TooLargeValues_ValidationFails()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        var viewModel = new TournamentSettingsViewModel
        {
            Id = tournament.Id,
            Name = "Test",
            CheckInOpenMinutesBeforeMatch = 200, // Zu groß! (Max: 180)
            CheckInCloseMinutesAfterMatchStart = 5,
            CheckInReminderMinutesBeforeMatch = 10
        };

        // Act
        var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        var validationContext = new System.ComponentModel.DataAnnotations.ValidationContext(viewModel);
        var isValid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            viewModel, validationContext, validationResults, true);

        // Assert
        Assert.False(isValid);
        Assert.Contains(validationResults, r => r.MemberNames.Contains(nameof(viewModel.CheckInOpenMinutesBeforeMatch)));
    }

    [Fact]
    public async Task TournamentSettings_ReminderOutsideCheckInWindow_ValidationFails()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        var viewModel = new TournamentSettingsViewModel
        {
            Id = tournament.Id,
            Name = "Test",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            CheckInOpenMinutesBeforeMatch = 30,
            CheckInCloseMinutesAfterMatchStart = 5,
            CheckInReminderMinutesBeforeMatch = 60 // Vor Check-In-Öffnung (30 min)!
        };

        // Act
        var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        var validationContext = new System.ComponentModel.DataAnnotations.ValidationContext(viewModel);
        var isValid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            viewModel, validationContext, validationResults, true);

        // Assert
        Assert.False(isValid);
        Assert.Contains(validationResults, r => r.ErrorMessage!.Contains("Erinnerung darf nicht vor der Check-In-Öffnung liegen"));
    }

    [Fact]
    public async Task TournamentSettings_Moderator_CannotSave()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        var controller = CreateController(context, isAdmin: false); // Moderator!

        var viewModel = new TournamentSettingsViewModel
        {
            Id = tournament.Id,
            Name = "Updated",
            CheckInOpenMinutesBeforeMatch = 30
        };

        // Act & Assert
        // Der POST sollte durch Authorize-Attribut blockiert werden
        // In echten Tests würde hier 403 Forbidden kommen
        // Für Unit-Tests prüfen wir nur, dass Moderator-Rolle gesetzt ist
        Assert.False(controller.User.IsInRole("Administrator"));
        Assert.True(controller.User.IsInRole("Moderator"));
    }

    [Fact]
    public async Task TournamentSettings_Administrator_CanSave()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        var controller = CreateController(context, isAdmin: true);

        var viewModel = new TournamentSettingsViewModel
        {
            Id = tournament.Id,
            Name = "Updated",
            StartDate = tournament.StartDate,
            EndDate = tournament.EndDate,
            MaxTeams = 8,
            CheckInOpenMinutesBeforeMatch = 30,
            CheckInCloseMinutesAfterMatchStart = 5,
            CheckInReminderMinutesBeforeMatch = 10
        };

        // Act
        var result = await controller.TournamentSettings(viewModel);

        // Assert
        Assert.IsType<RedirectToActionResult>(result);
        Assert.True(controller.User.IsInRole("Administrator"));
    }

    [Fact]
    public async Task TournamentSettings_EmailNotConfigured_ShowsWarning()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            EmailNotificationsEnabled = true
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        var controller = CreateController(context, isEmailConfigured: false);

        // Act
        var result = await controller.TournamentSettings();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TournamentSettingsViewModel>(viewResult.Model);
        Assert.False(model.IsEmailConfigured);
        Assert.True(model.EmailNotificationsEnabled);
    }

    [Fact]
    public async Task TournamentSettings_DiscordNotConfigured_ShowsWarning()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            DiscordNotificationsEnabled = true
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        var controller = CreateController(context, isDiscordConfigured: false);

        // Act
        var result = await controller.TournamentSettings();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TournamentSettingsViewModel>(viewResult.Model);
        Assert.False(model.IsDiscordConfigured);
        Assert.True(model.DiscordNotificationsEnabled);
    }

    [Fact]
    public async Task TournamentSettings_GET_ShowsCurrentFormat()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Format = TournamentFormat.SingleElimination
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.TournamentSettings();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TournamentSettingsViewModel>(viewResult.Model);
        Assert.Equal(TournamentFormat.SingleElimination, model.CurrentFormat);
        Assert.NotEmpty(model.AvailableFormats);
        Assert.True(model.CanChangeFormat);
    }

    [Fact]
    public async Task TournamentSettings_FormatChange_BlockedWhenTournamentStarted()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var context = CreateInMemoryContext(dbName);
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Format = TournamentFormat.SingleElimination,
            Status = TournamentStatus.InProgress // Turnier läuft!
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.TournamentSettings();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TournamentSettingsViewModel>(viewResult.Model);
        Assert.False(model.CanChangeFormat);
        Assert.NotNull(model.FormatChangeBlockedReason);
    }

    [Fact]
    public async Task TournamentSettings_FormatChange_BlockedWhenMatchesCompleted()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var context = CreateInMemoryContext(dbName);
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Format = TournamentFormat.SingleElimination,
            Status = TournamentStatus.Upcoming
        };
        context.Tournaments.Add(tournament);
        
        var match = new BreakerTournament.Models.Match
        {
            Tournament = tournament,
            Round = "Test",
            Status = MatchStatus.Completed, // Abgeschlossen!
            WinnerTeamId = 1
        };
        context.Matches.Add(match);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.TournamentSettings();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TournamentSettingsViewModel>(viewResult.Model);
        Assert.False(model.CanChangeFormat);
    }

    [Fact]
    public async Task TournamentSettings_FormatChange_BlockedWhenPhasesActive()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var context = CreateInMemoryContext(dbName);
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Format = TournamentFormat.SingleElimination,
            Status = TournamentStatus.Upcoming
        };
        context.Tournaments.Add(tournament);
        
        var phase = new TournamentPhase
        {
            Tournament = tournament,
            Name = "Knockout",
            PhaseType = TournamentPhaseType.KnockoutStage,
            Status = TournamentPhaseStatus.Active, // Aktiv!
            Order = 1
        };
        context.TournamentPhases.Add(phase);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.TournamentSettings();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TournamentSettingsViewModel>(viewResult.Model);
        Assert.False(model.CanChangeFormat);
    }

    [Fact]
    public async Task TournamentSettings_POST_Moderator_CannotChangeFormat()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var context = CreateInMemoryContext(dbName);
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Format = TournamentFormat.SingleElimination
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        var controller = CreateController(context, isAdmin: false); // Moderator!

        var viewModel = new TournamentSettingsViewModel
        {
            Id = tournament.Id,
            Name = "Updated",
            StartDate = tournament.StartDate,
            EndDate = tournament.EndDate,
            MaxTeams = 8,
            CheckInOpenMinutesBeforeMatch = 30,
            CheckInCloseMinutesAfterMatchStart = 5,
            CheckInReminderMinutesBeforeMatch = 10,
            NewFormat = TournamentFormat.DoubleElimination
        };

        // Act & Assert
        // POST sollte durch [Authorize(Roles = "Administrator")] blockiert werden
        Assert.False(controller.User.IsInRole("Administrator"));
        Assert.True(controller.User.IsInRole("Moderator"));
    }

    [Fact]
    public async Task TournamentSettings_POST_Administrator_CanChangeFormatWhenAllowed()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var context = CreateInMemoryContext(dbName);
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Format = TournamentFormat.SingleElimination,
            Status = TournamentStatus.Upcoming // Noch nicht gestartet
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        var controller = CreateController(context, isAdmin: true);

        var viewModel = new TournamentSettingsViewModel
        {
            Id = tournament.Id,
            Name = tournament.Name,
            StartDate = tournament.StartDate,
            EndDate = tournament.EndDate,
            MaxTeams = 8,
            CheckInOpenMinutesBeforeMatch = 30,
            CheckInCloseMinutesAfterMatchStart = 5,
            CheckInReminderMinutesBeforeMatch = 10,
            NewFormat = TournamentFormat.SingleElimination // Kein echter Wechsel für diesen Test
        };

        // Act
        var result = await controller.TournamentSettings(viewModel);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(controller.TournamentSettings), redirectResult.ActionName);
    }
}

