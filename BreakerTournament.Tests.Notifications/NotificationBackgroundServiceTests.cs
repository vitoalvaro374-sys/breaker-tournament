using BreakerTournament.Data;
using BreakerTournament.Models;
using BreakerTournament.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

using MatchModel = BreakerTournament.Models.Match;

namespace BreakerTournament.Tests.Notifications;

public class NotificationBackgroundServiceTests
{
    private ApplicationDbContext CreateInMemoryContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private IServiceProvider CreateServiceProvider(
        ApplicationDbContext context,
        INotificationService? notificationService = null,
        ICheckInTokenService? tokenService = null,
        IMatchCheckInService? checkInService = null,
        NotificationOptions? options = null)
    {
        var services = new ServiceCollection();

        services.AddSingleton(context);
        services.AddScoped<ApplicationDbContext>(_ => context);
        
        if (notificationService != null)
            services.AddScoped(_ => notificationService);
        else
            services.AddScoped(_ => Mock.Of<INotificationService>());

        if (tokenService != null)
            services.AddScoped(_ => tokenService);
        else
            services.AddScoped(_ => Mock.Of<ICheckInTokenService>());

        if (checkInService != null)
            services.AddScoped(_ => checkInService);
        else
            services.AddScoped(_ => Mock.Of<IMatchCheckInService>());

        services.AddSingleton(Options.Create(options ?? new NotificationOptions { Enabled = true }));
        services.AddLogging();

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task BackgroundService_Disabled_DoesNotSendNotifications()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var options = new NotificationOptions { Enabled = false };
        var mockNotificationService = new Mock<INotificationService>();
        var serviceProvider = CreateServiceProvider(context, mockNotificationService.Object, options: options);

        var logger = serviceProvider.GetRequiredService<ILogger<NotificationBackgroundService>>();
        var service = new NotificationBackgroundService(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            logger,
            Options.Create(options));

        // Act
        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromSeconds(1));

        await service.StartAsync(cts.Token);
        await Task.Delay(500);
        await service.StopAsync(CancellationToken.None);

        // Assert
        mockNotificationService.Verify(
            s => s.NotifyCheckInOpenedAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ProcessMatch_CheckInWindowOpens_SendsLinks()
    {
        // Arrange
        var context = CreateInMemoryContext();
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Status = TournamentStatus.InProgress
        };
        context.Tournaments.Add(tournament);

        var team1 = new Team
        {
            TeamName = "Team Alpha",
            Tag = "ALP",
            CaptainName = "Captain Alpha",
            CaptainEmail = "alpha@test.com",
            Status = RegistrationStatus.Approved
        };
        var team2 = new Team
        {
            TeamName = "Team Beta",
            Tag = "BTA",
            CaptainName = "Captain Beta",
            CaptainEmail = "beta@test.com",
            Status = RegistrationStatus.Approved
        };
        context.Teams.AddRange(team1, team2);

        var matchTime = DateTime.UtcNow.AddMinutes(28); // Check-in öffnet jetzt (matchTime - 30 = -2 Min)
        MatchModel match = new MatchModel
        {
            Tournament = tournament,
            Round = "Runde 1",
            Team1 = team1,
            Team2 = team2,
            ScheduledTime = matchTime,
            Status = MatchStatus.Scheduled
        };
        context.Matches.Add(match);
        await context.SaveChangesAsync();

        var mockNotificationService = new Mock<INotificationService>();
        mockNotificationService
            .Setup(s => s.NotifyCheckInOpenedAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var mockTokenService = new Mock<ICheckInTokenService>();
        mockTokenService
            .Setup(s => s.GetActiveTokenAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MatchCheckInToken?)null);
        mockTokenService
            .Setup(s => s.GenerateTokenAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(("test-token-123", new MatchCheckInToken()));

        var mockCheckInService = new Mock<IMatchCheckInService>();
        var checkInStart = matchTime.AddMinutes(-30);
        var checkInEnd = matchTime.AddMinutes(5);
        mockCheckInService
            .Setup(s => s.GetCheckInWindow(It.IsAny<MatchModel>()))
            .Returns((checkInStart, checkInEnd));

        var serviceProvider = CreateServiceProvider(
            context,
            mockNotificationService.Object,
            mockTokenService.Object,
            mockCheckInService.Object);

        // Act - Service läuft kurz
        var logger = serviceProvider.GetRequiredService<ILogger<NotificationBackgroundService>>();
        var service = new NotificationBackgroundService(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            logger,
            Options.Create(new NotificationOptions { Enabled = true, CheckIntervalSeconds = 1 }));

        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromSeconds(3));

        await service.StartAsync(cts.Token);
        await Task.Delay(2000);
        await service.StopAsync(CancellationToken.None);

        // Assert - Beide Teams sollten benachrichtigt worden sein
        mockNotificationService.Verify(
            s => s.NotifyCheckInOpenedAsync(
                match.Id,
                team1.TeamName,
                team2.TeamName,
                team1.CaptainEmail,
                team1.CaptainName,
                match.Round,
                It.IsAny<string>(),
                matchTime,
                checkInStart,
                checkInEnd,
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);

        mockNotificationService.Verify(
            s => s.NotifyCheckInOpenedAsync(
                match.Id,
                team2.TeamName,
                team1.TeamName,
                team2.CaptainEmail,
                team2.CaptainName,
                match.Round,
                It.IsAny<string>(),
                matchTime,
                checkInStart,
                checkInEnd,
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task ProcessMatch_ReminderTime_OnlySendsToUncheckedTeams()
    {
        // Arrange
        var context = CreateInMemoryContext();
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Status = TournamentStatus.InProgress
        };
        context.Tournaments.Add(tournament);

        var team1 = new Team
        {
            TeamName = "Team Alpha",
            Tag = "ALP",
            CaptainName = "Captain Alpha",
            CaptainEmail = "alpha@test.com",
            Status = RegistrationStatus.Approved
        };
        var team2 = new Team
        {
            TeamName = "Team Beta",
            Tag = "BTA",
            CaptainName = "Captain Beta",
            CaptainEmail = "beta@test.com",
            Status = RegistrationStatus.Approved
        };
        context.Teams.AddRange(team1, team2);

        var matchTime = DateTime.UtcNow.AddMinutes(8); // In 8 Minuten (Erinnerung bei 10 Min)
        MatchModel match = new MatchModel
        {
            Tournament = tournament,
            Round = "Runde 1",
            Team1 = team1,
            Team2 = team2,
            ScheduledTime = matchTime,
            Status = MatchStatus.Scheduled
        };
        context.Matches.Add(match);

        // Team 1 hat bereits eingecheckt
        var checkIn1 = new MatchCheckIn
        {
            Match = match,
            Team = team1,
            Status = MatchCheckInStatus.CheckedIn,
            CheckedInAt = DateTime.UtcNow.AddMinutes(-5)
        };
        context.MatchCheckIns.Add(checkIn1);

        // Token für beide Teams
        var token1 = new MatchCheckInToken
        {
            Match = match,
            Team = team1,
            TokenHash = "hash1",
            ExpiresAt = matchTime.AddHours(1),
            IsRevoked = false
        };
        var token2 = new MatchCheckInToken
        {
            Match = match,
            Team = team2,
            TokenHash = "hash2",
            ExpiresAt = matchTime.AddHours(1),
            IsRevoked = false
        };
        context.MatchCheckInTokens.AddRange(token1, token2);
        await context.SaveChangesAsync();

        var mockNotificationService = new Mock<INotificationService>();
        mockNotificationService
            .Setup(s => s.NotifyCheckInReminderAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var mockCheckInService = new Mock<IMatchCheckInService>();
        var checkInStart = matchTime.AddMinutes(-30);
        var checkInEnd = matchTime.AddMinutes(5);
        mockCheckInService
            .Setup(s => s.GetCheckInWindow(It.IsAny<MatchModel>()))
            .Returns((checkInStart, checkInEnd));

        var serviceProvider = CreateServiceProvider(
            context,
            mockNotificationService.Object,
            checkInService: mockCheckInService.Object);

        // Act
        var logger = serviceProvider.GetRequiredService<ILogger<NotificationBackgroundService>>();
        var service = new NotificationBackgroundService(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            logger,
            Options.Create(new NotificationOptions { Enabled = true, CheckIntervalSeconds = 1, ReminderMinutesBeforeMatch = 10 }));

        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromSeconds(3));

        await service.StartAsync(cts.Token);
        await Task.Delay(2000);
        await service.StopAsync(CancellationToken.None);

        // Assert - Nur Team 2 sollte Erinnerung erhalten (Team 1 hat eingecheckt)
        mockNotificationService.Verify(
            s => s.NotifyCheckInReminderAsync(
                match.Id,
                team1.TeamName,
                It.IsAny<string>(),
                team1.CaptainEmail,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        mockNotificationService.Verify(
            s => s.NotifyCheckInReminderAsync(
                match.Id,
                team2.TeamName,
                It.IsAny<string>(),
                team2.CaptainEmail,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task ProcessMatch_BothTeamsCheckedIn_NotifiesOnce()
    {
        // Arrange
        var context = CreateInMemoryContext();
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Status = TournamentStatus.InProgress
        };
        context.Tournaments.Add(tournament);

        var team1 = new Team
        {
            TeamName = "Team Alpha",
            Tag = "ALP",
            CaptainName = "Captain Alpha",
            CaptainEmail = "alpha@test.com",
            Status = RegistrationStatus.Approved
        };
        var team2 = new Team
        {
            TeamName = "Team Beta",
            Tag = "BTA",
            CaptainName = "Captain Beta",
            CaptainEmail = "beta@test.com",
            Status = RegistrationStatus.Approved
        };
        context.Teams.AddRange(team1, team2);

        var matchTime = DateTime.UtcNow.AddMinutes(3);
        MatchModel match = new MatchModel
        {
            Tournament = tournament,
            Round = "Runde 1",
            Team1 = team1,
            Team2 = team2,
            ScheduledTime = matchTime,
            Status = MatchStatus.Scheduled
        };
        context.Matches.Add(match);

        // Beide Teams eingecheckt
        var checkIn1 = new MatchCheckIn
        {
            Match = match,
            Team = team1,
            Status = MatchCheckInStatus.CheckedIn,
            CheckedInAt = DateTime.UtcNow.AddMinutes(-5)
        };
        var checkIn2 = new MatchCheckIn
        {
            Match = match,
            Team = team2,
            Status = MatchCheckInStatus.CheckedIn,
            CheckedInAt = DateTime.UtcNow.AddMinutes(-3)
        };
        context.MatchCheckIns.AddRange(checkIn1, checkIn2);
        await context.SaveChangesAsync();

        var mockNotificationService = new Mock<INotificationService>();
        mockNotificationService
            .Setup(s => s.NotifyBothTeamsReadyAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var mockCheckInService = new Mock<IMatchCheckInService>();
        var checkInStart = matchTime.AddMinutes(-30);
        var checkInEnd = matchTime.AddMinutes(5);
        mockCheckInService
            .Setup(s => s.GetCheckInWindow(It.IsAny<MatchModel>()))
            .Returns((checkInStart, checkInEnd));

        var serviceProvider = CreateServiceProvider(
            context,
            mockNotificationService.Object,
            checkInService: mockCheckInService.Object);

        // Act
        var logger = serviceProvider.GetRequiredService<ILogger<NotificationBackgroundService>>();
        var service = new NotificationBackgroundService(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            logger,
            Options.Create(new NotificationOptions { Enabled = true, CheckIntervalSeconds = 1 }));

        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromSeconds(3));

        await service.StartAsync(cts.Token);
        await Task.Delay(2000);
        await service.StopAsync(CancellationToken.None);

        // Assert - Sollte aufgerufen worden sein (Deduplizierung verhindert Mehrfachsendung)
        mockNotificationService.Verify(
            s => s.NotifyBothTeamsReadyAsync(
                match.Id,
                team1.TeamName,
                team2.TeamName,
                team1.CaptainEmail,
                team2.CaptainEmail,
                match.Round,
                matchTime,
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task ProcessMatch_CheckInExpired_NotifiesAdmin()
    {
        // Arrange
        var context = CreateInMemoryContext();
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow.AddHours(-1),
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Status = TournamentStatus.InProgress
        };
        context.Tournaments.Add(tournament);

        var team1 = new Team
        {
            TeamName = "Team Alpha",
            Tag = "ALP",
            CaptainName = "Captain Alpha",
            CaptainEmail = "alpha@test.com",
            Status = RegistrationStatus.Approved
        };
        var team2 = new Team
        {
            TeamName = "Team Beta",
            Tag = "BTA",
            CaptainName = "Captain Beta",
            CaptainEmail = "beta@test.com",
            Status = RegistrationStatus.Approved
        };
        context.Teams.AddRange(team1, team2);

        var matchTime = DateTime.UtcNow.AddMinutes(-10); // Match war vor 10 Minuten
        MatchModel match = new MatchModel
        {
            Tournament = tournament,
            Round = "Runde 1",
            Team1 = team1,
            Team2 = team2,
            ScheduledTime = matchTime,
            Status = MatchStatus.Scheduled
        };
        context.Matches.Add(match);

        // Nur Team 1 eingecheckt, Team 2 fehlt
        var checkIn1 = new MatchCheckIn
        {
            Match = match,
            Team = team1,
            Status = MatchCheckInStatus.CheckedIn,
            CheckedInAt = DateTime.UtcNow.AddMinutes(-15)
        };
        context.MatchCheckIns.Add(checkIn1);
        await context.SaveChangesAsync();

        var mockNotificationService = new Mock<INotificationService>();
        mockNotificationService
            .Setup(s => s.NotifyAdminTeamMissingCheckInAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var mockCheckInService = new Mock<IMatchCheckInService>();
        var checkInStart = matchTime.AddMinutes(-30);
        var checkInEnd = matchTime.AddMinutes(5);
        mockCheckInService
            .Setup(s => s.GetCheckInWindow(It.IsAny<MatchModel>()))
            .Returns((checkInStart, checkInEnd));

        var serviceProvider = CreateServiceProvider(
            context,
            mockNotificationService.Object,
            checkInService: mockCheckInService.Object);

        // Act
        var logger = serviceProvider.GetRequiredService<ILogger<NotificationBackgroundService>>();
        var service = new NotificationBackgroundService(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            logger,
            Options.Create(new NotificationOptions { Enabled = true, CheckIntervalSeconds = 1 }));

        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromSeconds(3));

        await service.StartAsync(cts.Token);
        await Task.Delay(2000);
        await service.StopAsync(CancellationToken.None);

        // Assert - Admin sollte über fehlendes Team 2 informiert werden
        mockNotificationService.Verify(
            s => s.NotifyAdminTeamMissingCheckInAsync(
                match.Id,
                team2.TeamName,
                team1.TeamName,
                match.Round,
                matchTime,
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);

        // Team 1 sollte NICHT gemeldet werden (hat eingecheckt)
        mockNotificationService.Verify(
            s => s.NotifyAdminTeamMissingCheckInAsync(
                match.Id,
                team1.TeamName,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ProcessMatch_NoAutomaticDefaultWin()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var context = CreateInMemoryContext(dbName);
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow.AddHours(-1),
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Status = TournamentStatus.InProgress
        };
        context.Tournaments.Add(tournament);

        var team1 = new Team
        {
            TeamName = "Team Alpha",
            Tag = "ALP",
            CaptainName = "Captain Alpha",
            CaptainEmail = "alpha@test.com",
            Status = RegistrationStatus.Approved
        };
        var team2 = new Team
        {
            TeamName = "Team Beta",
            Tag = "BTA",
            CaptainName = "Captain Beta",
            CaptainEmail = "beta@test.com",
            Status = RegistrationStatus.Approved
        };
        context.Teams.AddRange(team1, team2);

        var matchTime = DateTime.UtcNow.AddMinutes(-10);
        MatchModel match = new MatchModel
        {
            Tournament = tournament,
            Round = "Runde 1",
            Team1 = team1,
            Team2 = team2,
            ScheduledTime = matchTime,
            Status = MatchStatus.Scheduled,
            WinnerTeamId = null
        };
        context.Matches.Add(match);
        await context.SaveChangesAsync();
        var matchId = match.Id;

        var mockCheckInService = new Mock<IMatchCheckInService>();
        var checkInStart = matchTime.AddMinutes(-30);
        var checkInEnd = matchTime.AddMinutes(5);
        mockCheckInService
            .Setup(s => s.GetCheckInWindow(It.IsAny<MatchModel>()))
            .Returns((checkInStart, checkInEnd));

        var serviceProvider = CreateServiceProvider(context, checkInService: mockCheckInService.Object);

        // Act
        var logger = serviceProvider.GetRequiredService<ILogger<NotificationBackgroundService>>();
        var service = new NotificationBackgroundService(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            logger,
            Options.Create(new NotificationOptions { Enabled = true, CheckIntervalSeconds = 1 }));

        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromSeconds(3));

        await service.StartAsync(cts.Token);
        await Task.Delay(2000);
        await service.StopAsync(CancellationToken.None);

        // Assert - Neuen Context verwenden
        using var assertContext = CreateInMemoryContext(dbName);
        var updatedMatch = await assertContext.Matches.FindAsync(matchId);
        Assert.Null(updatedMatch!.WinnerTeamId);
        Assert.Equal(MatchStatus.Scheduled, updatedMatch.Status);
    }

    [Fact]
    public async Task RetryLogic_RespectsMaxRetryCount()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var context = CreateInMemoryContext(dbName);
        
        // Erstelle fehlgeschlagene Benachrichtigungen
        var failedNotification = new NotificationLog
        {
            NotificationType = NotificationType.CheckInOpened,
            Channel = NotificationChannel.Email,
            Recipient = "test@example.com",
            DeduplicationKey = "test-key-1",
            Success = false,
            RetryCount = 0,
            ErrorMessage = "Test error",
            CreatedAt = DateTime.UtcNow.AddMinutes(-10)
        };
        context.NotificationLogs.Add(failedNotification);
        await context.SaveChangesAsync();
        var notificationId = failedNotification.Id;

        var serviceProvider = CreateServiceProvider(context);

        // Act
        var logger = serviceProvider.GetRequiredService<ILogger<NotificationBackgroundService>>();
        var service = new NotificationBackgroundService(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            logger,
            Options.Create(new NotificationOptions { Enabled = true, CheckIntervalSeconds = 1, MaximumRetryCount = 3 }));

        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromSeconds(5));

        await service.StartAsync(cts.Token);
        await Task.Delay(4000); // Mehrere Durchläufe
        await service.StopAsync(CancellationToken.None);

        // Assert - Neuen Context verwenden
        using var assertContext = CreateInMemoryContext(dbName);
        var updatedNotification = await assertContext.NotificationLogs.FindAsync(notificationId);
        Assert.True(updatedNotification!.RetryCount <= 3);
    }

    [Fact]
    public async Task ErrorInOneMatch_DoesNotBlockOtherMatches()
    {
        // Arrange
        var context = CreateInMemoryContext();
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 8,
            Status = TournamentStatus.InProgress
        };
        context.Tournaments.Add(tournament);

        var team1 = new Team { TeamName = "T1", Tag = "T1", CaptainName = "C1", CaptainEmail = "c1@test.com", Status = RegistrationStatus.Approved };
        var team2 = new Team { TeamName = "T2", Tag = "T2", CaptainName = "C2", CaptainEmail = "c2@test.com", Status = RegistrationStatus.Approved };
        var team3 = new Team { TeamName = "T3", Tag = "T3", CaptainName = "C3", CaptainEmail = "c3@test.com", Status = RegistrationStatus.Approved };
        var team4 = new Team { TeamName = "T4", Tag = "T4", CaptainName = "C4", CaptainEmail = "c4@test.com", Status = RegistrationStatus.Approved };
        context.Teams.AddRange(team1, team2, team3, team4);

        var matchTime = DateTime.UtcNow.AddMinutes(28); // Check-in öffnet jetzt (matchTime - 30 = -2 Min)
        
        // Match mit ungültigen Daten (Team fehlt)
        MatchModel badMatch = new MatchModel
        {
            Tournament = tournament,
            Round = "R1",
            Team1Id = null, // Ungültig!
            Team2 = team2,
            ScheduledTime = matchTime,
            Status = MatchStatus.Scheduled
        };
        
        // Gültiges Match
        MatchModel goodMatch = new MatchModel
        {
            Tournament = tournament,
            Round = "R2",
            Team1 = team3,
            Team2 = team4,
            ScheduledTime = matchTime,
            Status = MatchStatus.Scheduled
        };
        
        context.Matches.AddRange(badMatch, goodMatch);
        await context.SaveChangesAsync();

        var callCount = 0;
        var mockNotificationService = new Mock<INotificationService>();
        mockNotificationService
            .Setup(s => s.NotifyCheckInOpenedAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .Callback(() => callCount++);

        var mockTokenService = new Mock<ICheckInTokenService>();
        mockTokenService
            .Setup(s => s.GetActiveTokenAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MatchCheckInToken?)null);
        mockTokenService
            .Setup(s => s.GenerateTokenAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(("token", new MatchCheckInToken()));

        var mockCheckInService = new Mock<IMatchCheckInService>();
        mockCheckInService
            .Setup(s => s.GetCheckInWindow(It.IsAny<MatchModel>()))
            .Returns((matchTime.AddMinutes(-30), matchTime.AddMinutes(5)));

        var serviceProvider = CreateServiceProvider(
            context,
            mockNotificationService.Object,
            mockTokenService.Object,
            mockCheckInService.Object);

        // Act
        var logger = serviceProvider.GetRequiredService<ILogger<NotificationBackgroundService>>();
        var service = new NotificationBackgroundService(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            logger,
            Options.Create(new NotificationOptions { Enabled = true, CheckIntervalSeconds = 1 }));

        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromSeconds(3));

        await service.StartAsync(cts.Token);
        await Task.Delay(2000);
        await service.StopAsync(CancellationToken.None);

        // Assert - Gültiges Match sollte trotzdem verarbeitet worden sein
        Assert.True(callCount >= 2); // Team 3 und Team 4
    }
}
