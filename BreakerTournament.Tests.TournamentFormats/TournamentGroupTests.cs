using BreakerTournament.Data;
using BreakerTournament.Models;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BreakerTournament.Tests.TournamentFormats;

public class TournamentGroupTests
{
    private ApplicationDbContext CreateInMemoryContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task TournamentGroup_CanBeCreated()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 16,
            Format = TournamentFormat.GroupStage
        };
        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();

        // Act
        var group = new TournamentGroup
        {
            TournamentId = tournament.Id,
            Name = "Gruppe A",
            DisplayOrder = 1
        };
        context.TournamentGroups.Add(group);
        await context.SaveChangesAsync();

        // Assert
        var savedGroup = await context.TournamentGroups.FindAsync(group.Id);
        Assert.NotNull(savedGroup);
        Assert.Equal("Gruppe A", savedGroup.Name);
        Assert.Equal(1, savedGroup.DisplayOrder);
        Assert.Equal(tournament.Id, savedGroup.TournamentId);
    }

    [Fact]
    public async Task TournamentGroup_UniqueNameIndex_IsConfigured()
    {
        // Arrange
        var context = CreateInMemoryContext();
        
        // Act - Prüfe dass der Index konfiguriert ist
        var entityType = context.Model.FindEntityType(typeof(TournamentGroup));
        var index = entityType?.GetIndexes()
            .FirstOrDefault(i => i.Properties.Any(p => p.Name == "TournamentId") && 
                                 i.Properties.Any(p => p.Name == "Name"));

        // Assert
        Assert.NotNull(index);
        Assert.True(index.IsUnique, "TournamentId+Name Index sollte unique sein");
    }

    [Fact]
    public async Task TournamentGroup_UniqueDisplayOrderIndex_IsConfigured()
    {
        // Arrange
        var context = CreateInMemoryContext();
        
        // Act - Prüfe dass der Index konfiguriert ist
        var entityType = context.Model.FindEntityType(typeof(TournamentGroup));
        var index = entityType?.GetIndexes()
            .FirstOrDefault(i => i.Properties.Any(p => p.Name == "TournamentId") && 
                                 i.Properties.Any(p => p.Name == "DisplayOrder"));

        // Assert
        Assert.NotNull(index);
        Assert.True(index.IsUnique, "TournamentId+DisplayOrder Index sollte unique sein");
    }

    [Fact]
    public async Task TournamentGroup_SameNameInDifferentTournaments_IsAllowed()
    {
        // Arrange
        var context = CreateInMemoryContext();
        
        var tournament1 = new Tournament
        {
            Name = "Tournament 1",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 16
        };
        var tournament2 = new Tournament
        {
            Name = "Tournament 2",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 16
        };
        context.Tournaments.AddRange(tournament1, tournament2);
        await context.SaveChangesAsync();

        // Act
        var group1 = new TournamentGroup
        {
            TournamentId = tournament1.Id,
            Name = "Gruppe A",
            DisplayOrder = 1
        };
        var group2 = new TournamentGroup
        {
            TournamentId = tournament2.Id,
            Name = "Gruppe A", // Gleicher Name, aber anderes Turnier
            DisplayOrder = 1
        };
        context.TournamentGroups.AddRange(group1, group2);
        await context.SaveChangesAsync();

        // Assert
        var groups = await context.TournamentGroups.ToListAsync();
        Assert.Equal(2, groups.Count);
        Assert.All(groups, g => Assert.Equal("Gruppe A", g.Name));
    }

    [Fact]
    public async Task GroupTeam_TeamCanBeAssignedToGroup()
    {
        // Arrange
        var context = CreateInMemoryContext();
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 16
        };
        context.Tournaments.Add(tournament);

        var team = new Team
        {
            TeamName = "Test Team",
            CaptainName = "Captain",
            CaptainEmail = "captain@test.com",
            Status = RegistrationStatus.Approved
        };
        context.Teams.Add(team);

        var group = new TournamentGroup
        {
            TournamentId = tournament.Id,
            Name = "Gruppe A",
            DisplayOrder = 1
        };
        context.TournamentGroups.Add(group);
        await context.SaveChangesAsync();

        // Act
        var groupTeam = new GroupTeam
        {
            TournamentGroupId = group.Id,
            TeamId = team.Id,
            Seed = 1
        };
        context.GroupTeams.Add(groupTeam);
        await context.SaveChangesAsync();

        // Assert
        var savedGroupTeam = await context.GroupTeams
            .Include(gt => gt.Team)
            .Include(gt => gt.TournamentGroup)
            .FirstOrDefaultAsync(gt => gt.Id == groupTeam.Id);
        
        Assert.NotNull(savedGroupTeam);
        Assert.Equal(team.Id, savedGroupTeam.TeamId);
        Assert.Equal(group.Id, savedGroupTeam.TournamentGroupId);
        Assert.Equal(1, savedGroupTeam.Seed);
        Assert.Equal("Test Team", savedGroupTeam.Team.TeamName);
        Assert.Equal("Gruppe A", savedGroupTeam.TournamentGroup.Name);
    }

    [Fact]
    public async Task GroupTeam_UniqueTeamInGroupIndex_IsConfigured()
    {
        // Arrange
        var context = CreateInMemoryContext();
        
        // Act - Prüfe dass der Index konfiguriert ist
        var entityType = context.Model.FindEntityType(typeof(GroupTeam));
        var index = entityType?.GetIndexes()
            .FirstOrDefault(i => i.Properties.Any(p => p.Name == "TournamentGroupId") && 
                                 i.Properties.Any(p => p.Name == "TeamId"));

        // Assert
        Assert.NotNull(index);
        Assert.True(index.IsUnique, "TournamentGroupId+TeamId Index sollte unique sein");
    }

    [Fact]
    public async Task Match_WithoutGroup_StillWorks()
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

        var team1 = new Team
        {
            TeamName = "Team 1",
            CaptainName = "Captain 1",
            CaptainEmail = "captain1@test.com",
            Status = RegistrationStatus.Approved
        };
        var team2 = new Team
        {
            TeamName = "Team 2",
            CaptainName = "Captain 2",
            CaptainEmail = "captain2@test.com",
            Status = RegistrationStatus.Approved
        };
        context.Teams.AddRange(team1, team2);
        await context.SaveChangesAsync();

        // Act - Match ohne TournamentGroupId
        var match = new Match
        {
            TournamentId = tournament.Id,
            Round = "Finale",
            Team1Id = team1.Id,
            Team2Id = team2.Id,
            Status = MatchStatus.Scheduled,
            TournamentGroupId = null // Explizit null
        };
        context.Matches.Add(match);
        await context.SaveChangesAsync();

        // Assert
        var savedMatch = await context.Matches
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .FirstOrDefaultAsync(m => m.Id == match.Id);
        
        Assert.NotNull(savedMatch);
        Assert.Null(savedMatch.TournamentGroupId);
        Assert.Null(savedMatch.TournamentGroup);
        Assert.Equal("Finale", savedMatch.Round);
        Assert.Equal(team1.Id, savedMatch.Team1Id);
        Assert.Equal(team2.Id, savedMatch.Team2Id);
    }

    [Fact]
    public async Task Match_WithGroup_Works()
    {
        // Arrange
        var context = CreateInMemoryContext();
        
        var tournament = new Tournament
        {
            Name = "Test Tournament",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            MaxTeams = 16,
            Format = TournamentFormat.GroupStage
        };
        context.Tournaments.Add(tournament);

        var team1 = new Team
        {
            TeamName = "Team 1",
            CaptainName = "Captain 1",
            CaptainEmail = "captain1@test.com",
            Status = RegistrationStatus.Approved
        };
        var team2 = new Team
        {
            TeamName = "Team 2",
            CaptainName = "Captain 2",
            CaptainEmail = "captain2@test.com",
            Status = RegistrationStatus.Approved
        };
        context.Teams.AddRange(team1, team2);

        var group = new TournamentGroup
        {
            TournamentId = tournament.Id,
            Name = "Gruppe A",
            DisplayOrder = 1
        };
        context.TournamentGroups.Add(group);
        await context.SaveChangesAsync();

        // Act
        var match = new Match
        {
            TournamentId = tournament.Id,
            TournamentGroupId = group.Id,
            Round = "Gruppe A - Spiel 1",
            Team1Id = team1.Id,
            Team2Id = team2.Id,
            Status = MatchStatus.Scheduled
        };
        context.Matches.Add(match);
        await context.SaveChangesAsync();

        // Assert
        var savedMatch = await context.Matches
            .Include(m => m.TournamentGroup)
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .FirstOrDefaultAsync(m => m.Id == match.Id);
        
        Assert.NotNull(savedMatch);
        Assert.NotNull(savedMatch.TournamentGroup);
        Assert.Equal(group.Id, savedMatch.TournamentGroupId);
        Assert.Equal("Gruppe A", savedMatch.TournamentGroup.Name);
    }
}
