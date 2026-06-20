using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using BreakerTournament.Models;

namespace BreakerTournament.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Tournament> Tournaments { get; set; }
    public DbSet<TournamentPhase> TournamentPhases { get; set; }
    public DbSet<TournamentGroup> TournamentGroups { get; set; }
    public DbSet<GroupTeam> GroupTeams { get; set; }
    public DbSet<Team> Teams { get; set; }
    public DbSet<Player> Players { get; set; }
    public DbSet<Match> Matches { get; set; }
    public DbSet<NewsArticle> NewsArticles { get; set; }
    public DbSet<ContactMessage> ContactMessages { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<MatchCheckIn> MatchCheckIns { get; set; }
    public DbSet<MatchCheckInToken> MatchCheckInTokens { get; set; }
    public DbSet<NotificationLog> NotificationLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Team - Player Beziehung
        modelBuilder.Entity<Player>()
            .HasOne(p => p.Team)
            .WithMany(t => t.Players)
            .HasForeignKey(p => p.TeamId)
            .OnDelete(DeleteBehavior.Cascade);

        // Match - Team Beziehungen
        modelBuilder.Entity<Match>()
            .HasOne(m => m.Team1)
            .WithMany(t => t.HomeMatches)
            .HasForeignKey(m => m.Team1Id)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Match>()
            .HasOne(m => m.Team2)
            .WithMany(t => t.AwayMatches)
            .HasForeignKey(m => m.Team2Id)
            .OnDelete(DeleteBehavior.Restrict);

        // Match - Tournament Beziehung
        modelBuilder.Entity<Match>()
            .HasOne(m => m.Tournament)
            .WithMany(t => t.Matches)
            .HasForeignKey(m => m.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        // TournamentPhase - Tournament Beziehung
        modelBuilder.Entity<TournamentPhase>()
            .HasOne(p => p.Tournament)
            .WithMany(t => t.Phases)
            .HasForeignKey(p => p.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Eindeutiger Index: Order muss innerhalb eines Turniers eindeutig sein
        modelBuilder.Entity<TournamentPhase>()
            .HasIndex(p => new { p.TournamentId, p.Order })
            .IsUnique();

        // Index auf PhaseType für Queries
        modelBuilder.Entity<TournamentPhase>()
            .HasIndex(p => p.PhaseType);

        // Match - TournamentPhase Beziehung (nullable, Restrict um Cascade-Zyklen zu vermeiden)
        modelBuilder.Entity<Match>()
            .HasOne(m => m.TournamentPhase)
            .WithMany()
            .HasForeignKey(m => m.TournamentPhaseId)
            .OnDelete(DeleteBehavior.Restrict);

        // MatchCheckIn - Match Beziehung
        modelBuilder.Entity<MatchCheckIn>()
            .HasOne(c => c.Match)
            .WithMany()
            .HasForeignKey(c => c.MatchId)
            .OnDelete(DeleteBehavior.Cascade);

        // MatchCheckIn - Team Beziehung
        modelBuilder.Entity<MatchCheckIn>()
            .HasOne(c => c.Team)
            .WithMany()
            .HasForeignKey(c => c.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        // Eindeutiger Index: Ein Team kann nur einmal pro Match einchecken
        modelBuilder.Entity<MatchCheckIn>()
            .HasIndex(c => new { c.MatchId, c.TeamId })
            .IsUnique();

        // Indizes für bessere Performance
        modelBuilder.Entity<Team>()
            .HasIndex(t => t.Status);

        modelBuilder.Entity<Match>()
            .HasIndex(m => m.Status);

        modelBuilder.Entity<NewsArticle>()
            .HasIndex(n => n.PublishedAt);

        modelBuilder.Entity<MatchCheckIn>()
            .HasIndex(c => c.Status);

        // MatchCheckInToken - Match Beziehung
        modelBuilder.Entity<MatchCheckInToken>()
            .HasOne(t => t.Match)
            .WithMany()
            .HasForeignKey(t => t.MatchId)
            .OnDelete(DeleteBehavior.Cascade);

        // MatchCheckInToken - Team Beziehung
        modelBuilder.Entity<MatchCheckInToken>()
            .HasOne(t => t.Team)
            .WithMany()
            .HasForeignKey(t => t.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        // Eindeutiger Index auf TokenHash (für schnelle Token-Suche)
        modelBuilder.Entity<MatchCheckInToken>()
            .HasIndex(t => t.TokenHash)
            .IsUnique();

        // Index auf ExpiresAt (für Cleanup-Queries)
        modelBuilder.Entity<MatchCheckInToken>()
            .HasIndex(t => t.ExpiresAt);

        // Zusammengesetzter Index auf MatchId und TeamId (für aktive Token-Suche)
        modelBuilder.Entity<MatchCheckInToken>()
            .HasIndex(t => new { t.MatchId, t.TeamId });

        // TournamentGroup - Tournament Beziehung
        modelBuilder.Entity<TournamentGroup>()
            .HasOne(g => g.Tournament)
            .WithMany()
            .HasForeignKey(g => g.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        // TournamentGroup - TournamentPhase Beziehung (nullable)
        modelBuilder.Entity<TournamentGroup>()
            .HasOne(g => g.TournamentPhase)
            .WithMany()
            .HasForeignKey(g => g.TournamentPhaseId)
            .OnDelete(DeleteBehavior.Restrict);

        // Eindeutiger Index: Gruppenname muss innerhalb eines Turniers eindeutig sein
        modelBuilder.Entity<TournamentGroup>()
            .HasIndex(g => new { g.TournamentId, g.Name })
            .IsUnique();

        // Eindeutiger Index: DisplayOrder muss innerhalb eines Turniers eindeutig sein
        modelBuilder.Entity<TournamentGroup>()
            .HasIndex(g => new { g.TournamentId, g.DisplayOrder })
            .IsUnique();

        // Index auf TournamentPhaseId für Queries
        modelBuilder.Entity<TournamentGroup>()
            .HasIndex(g => g.TournamentPhaseId);

        // GroupTeam - TournamentGroup Beziehung
        modelBuilder.Entity<GroupTeam>()
            .HasOne(gt => gt.TournamentGroup)
            .WithMany(g => g.GroupTeams)
            .HasForeignKey(gt => gt.TournamentGroupId)
            .OnDelete(DeleteBehavior.Cascade);

        // GroupTeam - Team Beziehung
        modelBuilder.Entity<GroupTeam>()
            .HasOne(gt => gt.Team)
            .WithMany()
            .HasForeignKey(gt => gt.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        // Eindeutiger Index: Team darf innerhalb einer Gruppe nur einmal vorkommen
        modelBuilder.Entity<GroupTeam>()
            .HasIndex(gt => new { gt.TournamentGroupId, gt.TeamId })
            .IsUnique();

        // Match - TournamentGroup Beziehung (nullable, Restrict)
        modelBuilder.Entity<Match>()
            .HasOne(m => m.TournamentGroup)
            .WithMany(g => g.Matches)
            .HasForeignKey(m => m.TournamentGroupId)
            .OnDelete(DeleteBehavior.Restrict);

        // Index auf TournamentGroupId am Match
        modelBuilder.Entity<Match>()
            .HasIndex(m => m.TournamentGroupId);
    }
}
