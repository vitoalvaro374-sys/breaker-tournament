using BreakerTournament.Data;
using BreakerTournament.Models;

namespace BreakerTournament.Services;

public class DatabaseSeeder
{
    private readonly ApplicationDbContext _context;

    public DatabaseSeeder(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task SeedAsync()
    {
        // Prüfen ob bereits Daten vorhanden sind
        if (_context.Tournaments.Any())
        {
            return; // Datenbank wurde bereits geseedet
        }

        // Tournament erstellen
        var tournament = new Tournament
        {
            Name = "Breaker Tournament",
            Description = "Das ultimative League of Legends Community-Turnier! Die besten Amateur-Teams kämpfen um Ruhm und Ehre. Zeigt euer Können auf der großen Bühne!",
            StartDate = new DateTime(2026, 7, 1),
            EndDate = new DateTime(2026, 7, 15),
            MaxTeams = 16,
            RegistrationOpen = true,
            Status = TournamentStatus.Registration,
            CreatedAt = DateTime.Now
        };
        _context.Tournaments.Add(tournament);
        await _context.SaveChangesAsync();

        // 8 Teams erstellen
        var teams = new List<Team>
        {
            new Team
            {
                TeamName = "Phoenix Rising",
                Tag = "PHX",
                Description = "Aus der Asche wiedergeboren - wir kämpfen bis zum letzten Atemzug!",
                CaptainName = "Max Schneider",
                CaptainEmail = "max.schneider@example.com",
                DiscordName = "PhoenixMax#1234",
                Status = RegistrationStatus.Approved,
                CreatedAt = DateTime.Now.AddDays(-10)
            },
            new Team
            {
                TeamName = "Cyber Dragons",
                Tag = "CDR",
                Description = "Digitale Bestien mit mechanischem Skill und taktischer Überlegenheit.",
                CaptainName = "Anna Weber",
                CaptainEmail = "anna.weber@example.com",
                DiscordName = "CyberAnna#5678",
                Status = RegistrationStatus.Approved,
                CreatedAt = DateTime.Now.AddDays(-9)
            },
            new Team
            {
                TeamName = "Shadow Wolves",
                Tag = "SHW",
                Description = "Im Schatten lauern wir, im Rudel schlagen wir zu!",
                CaptainName = "Tom Müller",
                CaptainEmail = "tom.mueller@example.com",
                DiscordName = "WolfTom#9012",
                Status = RegistrationStatus.Approved,
                CreatedAt = DateTime.Now.AddDays(-8)
            },
            new Team
            {
                TeamName = "Neon Knights",
                Tag = "NNK",
                Description = "Ritter der modernen Zeit - ehrenvoll und siegessicher.",
                CaptainName = "Lisa Schmidt",
                CaptainEmail = "lisa.schmidt@example.com",
                DiscordName = "NeonLisa#3456",
                Status = RegistrationStatus.Approved,
                CreatedAt = DateTime.Now.AddDays(-7)
            },
            new Team
            {
                TeamName = "Quantum Reapers",
                Tag = "QRP",
                Description = "Wir ernten Siege in allen Dimensionen!",
                CaptainName = "Felix Wagner",
                CaptainEmail = "felix.wagner@example.com",
                DiscordName = "QuantumFelix#7890",
                Status = RegistrationStatus.Approved,
                CreatedAt = DateTime.Now.AddDays(-6)
            },
            new Team
            {
                TeamName = "Thunder Strikers",
                Tag = "TSK",
                Description = "Schnell wie der Blitz, stark wie der Donner!",
                CaptainName = "Sarah Becker",
                CaptainEmail = "sarah.becker@example.com",
                DiscordName = "ThunderSarah#2345",
                Status = RegistrationStatus.Approved,
                CreatedAt = DateTime.Now.AddDays(-5)
            },
            new Team
            {
                TeamName = "Void Legends",
                Tag = "VDL",
                Description = "Aus dem Nichts entstanden, zur Legende geworden.",
                CaptainName = "Chris Fischer",
                CaptainEmail = "chris.fischer@example.com",
                DiscordName = "VoidChris#6789",
                Status = RegistrationStatus.Approved,
                CreatedAt = DateTime.Now.AddDays(-4)
            },
            new Team
            {
                TeamName = "Crystal Guardians",
                Tag = "CGD",
                Description = "Wir beschützen unseren Nexus mit kristallener Härte!",
                CaptainName = "Nina Hoffmann",
                CaptainEmail = "nina.hoffmann@example.com",
                DiscordName = "CrystalNina#0123",
                Status = RegistrationStatus.Approved,
                CreatedAt = DateTime.Now.AddDays(-3)
            },
            // Zusätzliche Teams mit verschiedenen Status
            new Team
            {
                TeamName = "Bronze Warriors",
                Tag = "BWR",
                Description = "Noch in Bronze, aber mit Gold-Mentalität!",
                CaptainName = "Kevin Klein",
                CaptainEmail = "kevin.klein@example.com",
                DiscordName = "BronzeKevin#4567",
                Status = RegistrationStatus.Pending,
                CreatedAt = DateTime.Now.AddDays(-2)
            },
            new Team
            {
                TeamName = "Toxic Trolls",
                Tag = "TTL",
                Description = "Wir trollen nicht nur, wir gewinnen auch!",
                CaptainName = "Marco Lang",
                CaptainEmail = "marco.lang@example.com",
                DiscordName = "ToxicMarco#8901",
                Status = RegistrationStatus.Rejected,
                CreatedAt = DateTime.Now.AddDays(-1)
            }
        };

        _context.Teams.AddRange(teams);
        await _context.SaveChangesAsync();

        // Spieler für jedes genehmigte Team erstellen
        var players = new List<Player>();
        var playerNames = new Dictionary<int, (string Display, string Riot)[]>
        {
            [0] = new[] // Phoenix Rising
            {
                ("PhoenixTop", "PhoenixTop#EUW1"),
                ("PhoenixJungle", "PhoenixJgl#EUW1"),
                ("PhoenixMid", "PhoenixMid#EUW1"),
                ("PhoenixADC", "PhoenixADC#EUW1"),
                ("PhoenixSupp", "PhoenixSup#EUW1"),
                ("PhoenixSub", "PhoenixSub#EUW1")
            },
            [1] = new[] // Cyber Dragons
            {
                ("DragonSlayer", "DragonTop#EUW2"),
                ("CyberJungler", "CyberJgl#EUW2"),
                ("MidDragon", "MidDragon#EUW2"),
                ("ADCarry47", "ADC47#EUW2"),
                ("SupportBot", "SuppBot#EUW2"),
                ("DragonSub", "DragonSub#EUW2")
            },
            [2] = new[] // Shadow Wolves
            {
                ("AlphaWolf", "AlphaWolf#EUW3"),
                ("PackHunter", "PackHunt#EUW3"),
                ("LoneWolf", "LoneWolf#EUW3"),
                ("NightHowler", "NightHowl#EUW3"),
                ("WolfGuard", "WolfGuard#EUW3")
            },
            [3] = new[] // Neon Knights
            {
                ("SirNeon", "SirNeon#EUW4"),
                ("KnightRider", "KnightRide#EUW4"),
                ("LadyNeon", "LadyNeon#EUW4"),
                ("NeonArcher", "NeonArch#EUW4"),
                ("ShieldBearer", "ShieldBear#EUW4"),
                ("NeonReserve", "NeonRes#EUW4")
            },
            [4] = new[] // Quantum Reapers
            {
                ("QuantumLeap", "QLeap#EUW5"),
                ("ReaperKing", "ReaperK#EUW5"),
                ("Schrodinger", "Schrod#EUW5"),
                ("DeathMark", "DeathMark#EUW5"),
                ("SoulCollector", "SoulCol#EUW5")
            },
            [5] = new[] // Thunder Strikers
            {
                ("ThunderGod", "ThunderG#EUW6"),
                ("LightningFast", "Lightning#EUW6"),
                ("StormCaller", "StormCall#EUW6"),
                ("BoltShooter", "BoltShoot#EUW6"),
                ("StaticShock", "Static#EUW6"),
                ("ThunderSub", "ThunderS#EUW6")
            },
            [6] = new[] // Void Legends
            {
                ("VoidWalker", "VoidWalk#EUW7"),
                ("VoidSeeker", "VoidSeek#EUW7"),
                ("VoidMaster", "VoidMast#EUW7"),
                ("VoidBringer", "VoidBring#EUW7"),
                ("VoidWatcher", "VoidWatch#EUW7")
            },
            [7] = new[] // Crystal Guardians
            {
                ("CrystalTop", "CrystalT#EUW8"),
                ("GemJungler", "GemJgl#EUW8"),
                ("DiamondMid", "DiamondM#EUW8"),
                ("ShardADC", "ShardADC#EUW8"),
                ("AmethystSup", "AmethystS#EUW8"),
                ("CrystalSub", "CrystalS#EUW8")
            }
        };

        var positions = new[] { PlayerPosition.Top, PlayerPosition.Jungle, PlayerPosition.Mid, PlayerPosition.ADC, PlayerPosition.Support };

        for (int i = 0; i < 8; i++)
        {
            var team = teams[i];
            var teamPlayers = playerNames[i];
            
            for (int j = 0; j < teamPlayers.Length; j++)
            {
                var isSubstitute = j >= 5;
                players.Add(new Player
                {
                    DisplayName = teamPlayers[j].Display,
                    RiotId = teamPlayers[j].Riot,
                    Position = isSubstitute ? positions[0] : positions[j], // Subs bekommen Top als Default
                    IsSubstitute = isSubstitute,
                    Team = team
                });
            }
        }

        _context.Players.AddRange(players);
        await _context.SaveChangesAsync();

        // Matches erstellen
        var matches = new List<Match>
        {
            // Viertelfinale - bereits gespielt
            new Match
            {
                Tournament = tournament,
                Round = "Viertelfinale",
                Team1 = teams[0], // Phoenix Rising
                Team2 = teams[1], // Cyber Dragons
                ScheduledTime = new DateTime(2026, 6, 15, 18, 0, 0),
                BestOf = 3,
                Team1Score = 2,
                Team2Score = 1,
                WinnerTeamId = teams[0].Id,
                Status = MatchStatus.Completed,
                StreamLink = "https://twitch.tv/breakertournament",
                CreatedAt = DateTime.Now.AddDays(-4)
            },
            new Match
            {
                Tournament = tournament,
                Round = "Viertelfinale",
                Team1 = teams[2], // Shadow Wolves
                Team2 = teams[3], // Neon Knights
                ScheduledTime = new DateTime(2026, 6, 15, 20, 0, 0),
                BestOf = 3,
                Team1Score = 2,
                Team2Score = 0,
                WinnerTeamId = teams[2].Id,
                Status = MatchStatus.Completed,
                StreamLink = "https://twitch.tv/breakertournament",
                CreatedAt = DateTime.Now.AddDays(-4)
            },
            new Match
            {
                Tournament = tournament,
                Round = "Viertelfinale",
                Team1 = teams[4], // Quantum Reapers
                Team2 = teams[5], // Thunder Strikers
                ScheduledTime = new DateTime(2026, 6, 16, 18, 0, 0),
                BestOf = 3,
                Team1Score = 1,
                Team2Score = 2,
                WinnerTeamId = teams[5].Id,
                Status = MatchStatus.Completed,
                StreamLink = "https://twitch.tv/breakertournament",
                CreatedAt = DateTime.Now.AddDays(-3)
            },
            new Match
            {
                Tournament = tournament,
                Round = "Viertelfinale",
                Team1 = teams[6], // Void Legends
                Team2 = teams[7], // Crystal Guardians
                ScheduledTime = new DateTime(2026, 6, 16, 20, 0, 0),
                BestOf = 3,
                Team1Score = 2,
                Team2Score = 1,
                WinnerTeamId = teams[6].Id,
                Status = MatchStatus.Completed,
                StreamLink = "https://twitch.tv/breakertournament",
                CreatedAt = DateTime.Now.AddDays(-3)
            },
            // Halbfinale - geplant
            new Match
            {
                Tournament = tournament,
                Round = "Halbfinale",
                Team1 = teams[0], // Phoenix Rising (Sieger VF1)
                Team2 = teams[2], // Shadow Wolves (Sieger VF2)
                ScheduledTime = new DateTime(2026, 6, 22, 18, 0, 0),
                BestOf = 5,
                Team1Score = 0,
                Team2Score = 0,
                Status = MatchStatus.Scheduled,
                StreamLink = "https://twitch.tv/breakertournament",
                CreatedAt = DateTime.Now.AddDays(-2)
            },
            new Match
            {
                Tournament = tournament,
                Round = "Halbfinale",
                Team1 = teams[5], // Thunder Strikers (Sieger VF3)
                Team2 = teams[6], // Void Legends (Sieger VF4)
                ScheduledTime = new DateTime(2026, 6, 22, 20, 0, 0),
                BestOf = 5,
                Team1Score = 0,
                Team2Score = 0,
                Status = MatchStatus.Scheduled,
                StreamLink = "https://twitch.tv/breakertournament",
                CreatedAt = DateTime.Now.AddDays(-2)
            },
            // Finale - geplant (TBD)
            new Match
            {
                Tournament = tournament,
                Round = "Finale",
                Team1Id = null, // Wird später gesetzt
                Team2Id = null, // Wird später gesetzt
                ScheduledTime = new DateTime(2026, 6, 29, 19, 0, 0),
                BestOf = 5,
                Team1Score = 0,
                Team2Score = 0,
                Status = MatchStatus.Scheduled,
                StreamLink = "https://twitch.tv/breakertournament",
                CreatedAt = DateTime.Now.AddDays(-1)
            },
            // Freundschaftsspiel
            new Match
            {
                Tournament = tournament,
                Round = "Gruppenphase",
                Team1 = teams[1], // Cyber Dragons
                Team2 = teams[3], // Neon Knights
                ScheduledTime = new DateTime(2026, 6, 10, 19, 0, 0),
                BestOf = 1,
                Team1Score = 0,
                Team2Score = 1,
                WinnerTeamId = teams[3].Id,
                Status = MatchStatus.Completed,
                CreatedAt = DateTime.Now.AddDays(-9)
            }
        };

        _context.Matches.AddRange(matches);
        await _context.SaveChangesAsync();

        // News-Artikel erstellen
        var newsArticles = new List<NewsArticle>
        {
            new NewsArticle
            {
                Title = "Breaker Tournament startet - Jetzt anmelden!",
                Content = @"Wir freuen uns riesig, das erste Breaker Tournament ankündigen zu können! 
                
Das Community-Turnier bietet allen League of Legends Spielern die Möglichkeit, sich auf großer Bühne zu beweisen. Egal ob ihr erfahrene Veteranen oder ambitionierte Newcomer seid - hier ist für jeden Platz!

**Was erwartet euch?**
- Spannende Best-of-3 und Best-of-5 Matches
- Professionelle Streams auf Twitch
- Eine faire und spaßige Turnieratmosphäre
- Die Chance, neue Teams kennenzulernen

**Wie könnt ihr teilnehmen?**
Stellt ein Team mit mindestens 5 Spielern zusammen und meldet euch über unsere Website an. Die Anmeldephase läuft noch bis zum 25. Juni!

Wir sehen uns auf der Kluft!
Euer Breaker Tournament Team",
                PublishedAt = DateTime.Now.AddDays(-12),
                IsPublished = true,
                Author = "Tournament Administration"
            },
            new NewsArticle
            {
                Title = "Viertelfinale abgeschlossen - Das waren die Highlights!",
                Content = @"Die Viertelfinale sind gespielt und wir haben vier verdiente Gewinner!

**Match-Zusammenfassungen:**

🔥 **Phoenix Rising vs. Cyber Dragons (2:1)**
Ein unglaublich spannendes Match! Nach einem 0:1-Rückstand zeigten die Phoenix Rising, warum sie zu den Favoriten gehören. PhoenixMid dominierte die letzten beiden Spiele mit perfekten Roams.

🐺 **Shadow Wolves vs. Neon Knights (2:0)**
Die Wölfe zeigten keine Gnade! Mit aggressivem Early Game und perfekter Makro-Kontrolle ließen sie den Neon Knights keine Chance. AlphaWolf war mit 14/2/8 über beide Games MVP.

⚡ **Quantum Reapers vs. Thunder Strikers (1:2)**
Der Underdog schlägt zu! Die Thunder Strikers überraschten mit kreativen Picks und unkonventionellen Strategien. LightningFast zeigte auf Jungle warum Tempo alles ist.

🌌 **Void Legends vs. Crystal Guardians (2:1)**
Ein Nervenkrieg! Drei Spiele, die alle über 40 Minuten gingen. Am Ende setzten sich die Void Legends knapp durch, dank VoidMasters clutch Plays im Teamfight.

Die Halbfinale finden am 22. Juni statt - seid dabei!",
                PublishedAt = DateTime.Now.AddDays(-3),
                IsPublished = true,
                Author = "MatchAnalyst_Mike"
            },
            new NewsArticle
            {
                Title = "Halbfinale Preview - Wer kommt ins Finale?",
                Content = @"Am kommenden Samstag stehen die Halbfinale an! Vier Teams, zwei Matches, ein Ziel: Das Finale!

**Match 1: Phoenix Rising vs. Shadow Wolves (18:00 Uhr)**

Die Phoenix Rising gelten als Favoriten, aber die Shadow Wolves haben bisher jeden Gegner dominiert. Das wird ein Clash der Titanen! Phoenix Rising setzt auf late-game Scaling, während die Wolves für ihr aggressives Early Game bekannt sind.

**Schlüsselduelle:**
- Top: PhoenixTop vs. AlphaWolf - Beide mechanisch stark
- Mid: PhoenixMid vs. LoneWolf - Roaming vs. Farm
- Jungle: PhoenixJungle vs. PackHunter - Pathing ist alles

**Match 2: Thunder Strikers vs. Void Legends (20:00 Uhr)**

Die Überraschung des Turniers gegen die mysteriösen Void Legends! Thunder Strikers haben bewiesen, dass sie jeden schlagen können, aber Void Legends sind extrem konstant.

**Schlüsselduelle:**
- ADC: BoltShooter vs. VoidBringer - Wer trägt härter?
- Support: StaticShock vs. VoidWatcher - Vision Game entscheidet
- Jungle: LightningFast vs. VoidSeeker - Tempo vs. Kontrolle

Beide Matches werden Best-of-5 gespielt. Schaltet ein auf twitch.tv/breakertournament!

Unsere Predictions:
- Phoenix Rising 3:2 Shadow Wolves
- Void Legends 3:1 Thunder Strikers

Was sagt ihr? Schreibt eure Vorhersagen in die Kommentare!",
                PublishedAt = DateTime.Now.AddHours(-6),
                IsPublished = true,
                Author = "Tournament Administration"
            }
        };

        _context.NewsArticles.AddRange(newsArticles);
        await _context.SaveChangesAsync();
    }
}
