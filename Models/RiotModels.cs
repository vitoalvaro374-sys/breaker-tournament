namespace BreakerTournament.Models;

/// <summary>
/// Riot Games API Response Modelle
/// </summary>

// Account-V1: Account by Riot ID (Name#Tag)
public class RiotAccount
{
    public string Puuid { get; set; } = string.Empty;
    public string GameName { get; set; } = string.Empty;
    public string TagLine { get; set; } = string.Empty;
}

// Summoner-V4: Summoner Details
public class RiotSummoner
{
    public string Id { get; set; } = string.Empty; // Encrypted Summoner ID
    public string AccountId { get; set; } = string.Empty;
    public string Puuid { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int ProfileIconId { get; set; }
    public long RevisionDate { get; set; }
    public int SummonerLevel { get; set; }
}

// League-V4: Ranked Stats
public class RiotLeagueEntry
{
    public string LeagueId { get; set; } = string.Empty;
    public string SummonerId { get; set; } = string.Empty;
    public string SummonerName { get; set; } = string.Empty;
    public string QueueType { get; set; } = string.Empty; // RANKED_SOLO_5x5, RANKED_FLEX_SR
    public string Tier { get; set; } = string.Empty; // IRON, BRONZE, SILVER, GOLD, PLATINUM, EMERALD, DIAMOND, MASTER, GRANDMASTER, CHALLENGER
    public string Rank { get; set; } = string.Empty; // I, II, III, IV
    public int LeaguePoints { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public bool HotStreak { get; set; }
    public bool Veteran { get; set; }
    public bool FreshBlood { get; set; }
    public bool Inactive { get; set; }
}

// Champion-Mastery-V4: Champion Mastery
public class RiotChampionMastery
{
    public string ChampionId { get; set; } = string.Empty;
    public int ChampionLevel { get; set; }
    public int ChampionPoints { get; set; }
    public long LastPlayTime { get; set; }
    public int ChampionPointsSinceLastLevel { get; set; }
    public int ChampionPointsUntilNextLevel { get; set; }
    public bool ChestGranted { get; set; }
    public int TokensEarned { get; set; }
}

/// <summary>
/// Internes Modell für gecachte Spieler-Daten
/// </summary>
public class PlayerRiotData
{
    public string Puuid { get; set; } = string.Empty;
    public string SummonerId { get; set; } = string.Empty;
    public string GameName { get; set; } = string.Empty;
    public string TagLine { get; set; } = string.Empty;
    public int SummonerLevel { get; set; }
    public int ProfileIconId { get; set; }
    
    // Ranked Solo/Duo 5v5
    public string? SoloQueueTier { get; set; }
    public string? SoloQueueRank { get; set; }
    public int SoloQueueLP { get; set; }
    public int SoloQueueWins { get; set; }
    public int SoloQueueLosses { get; set; }
    
    // Ranked Flex 5v5
    public string? FlexQueueTier { get; set; }
    public string? FlexQueueRank { get; set; }
    public int FlexQueueLP { get; set; }
    public int FlexQueueWins { get; set; }
    public int FlexQueueLosses { get; set; }
    
    public DateTime LastUpdated { get; set; }
    
    // Helper Properties
    public string RiotId => $"{GameName}#{TagLine}";
    
    public string SoloQueueFullRank => 
        string.IsNullOrEmpty(SoloQueueTier) 
            ? "Unranked" 
            : (SoloQueueTier == "MASTER" || SoloQueueTier == "GRANDMASTER" || SoloQueueTier == "CHALLENGER")
                ? $"{FormatTierName(SoloQueueTier)} {SoloQueueLP} LP"
                : $"{FormatTierName(SoloQueueTier)} {SoloQueueRank}";
    
    public string FlexQueueFullRank => 
        string.IsNullOrEmpty(FlexQueueTier) 
            ? "Unranked" 
            : (FlexQueueTier == "MASTER" || FlexQueueTier == "GRANDMASTER" || FlexQueueTier == "CHALLENGER")
                ? $"{FormatTierName(FlexQueueTier)} {FlexQueueLP} LP"
                : $"{FormatTierName(FlexQueueTier)} {FlexQueueRank}";
    
    public int SoloQueueTotalGames => SoloQueueWins + SoloQueueLosses;
    public double SoloQueueWinRate => SoloQueueTotalGames > 0 ? (double)SoloQueueWins / SoloQueueTotalGames * 100 : 0;
    
    public int FlexQueueTotalGames => FlexQueueWins + FlexQueueLosses;
    public double FlexQueueWinRate => FlexQueueTotalGames > 0 ? (double)FlexQueueWins / FlexQueueTotalGames * 100 : 0;
    
    // Numerischer Wert für Ranking (für Sortierung)
    public int SoloQueueNumericRank => CalculateNumericRank(SoloQueueTier, SoloQueueRank, SoloQueueLP);
    public int FlexQueueNumericRank => CalculateNumericRank(FlexQueueTier, FlexQueueRank, FlexQueueLP);
    
    private static string FormatTierName(string tier)
    {
        return tier switch
        {
            "IRON" => "Iron",
            "BRONZE" => "Bronze",
            "SILVER" => "Silver",
            "GOLD" => "Gold",
            "PLATINUM" => "Platinum",
            "EMERALD" => "Emerald",
            "DIAMOND" => "Diamond",
            "MASTER" => "Master",
            "GRANDMASTER" => "Grandmaster",
            "CHALLENGER" => "Challenger",
            _ => tier
        };
    }
    
    private static int CalculateNumericRank(string? tier, string? rank, int lp)
    {
        if (string.IsNullOrEmpty(tier)) return 0;
        
        int baseScore = tier switch
        {
            "IRON" => 1000,
            "BRONZE" => 2000,
            "SILVER" => 3000,
            "GOLD" => 4000,
            "PLATINUM" => 5000,
            "EMERALD" => 6000,
            "DIAMOND" => 7000,
            "MASTER" => 8000,
            "GRANDMASTER" => 9000,
            "CHALLENGER" => 10000,
            _ => 0
        };
        
        int rankScore = rank switch
        {
            "IV" => 0,
            "III" => 100,
            "II" => 200,
            "I" => 300,
            _ => 0
        };
        
        return baseScore + rankScore + lp;
    }
}

// Match-V5: Match History & Details
public class RiotMatch
{
    public MatchMetadata Metadata { get; set; } = new();
    public MatchInfo Info { get; set; } = new();
}

public class MatchMetadata
{
    public string DataVersion { get; set; } = string.Empty;
    public string MatchId { get; set; } = string.Empty;
    public List<string> Participants { get; set; } = new(); // PUUIDs
}

public class MatchInfo
{
    public long GameCreation { get; set; }
    public long GameDuration { get; set; } // in seconds
    public long GameEndTimestamp { get; set; }
    public long GameId { get; set; }
    public string GameMode { get; set; } = string.Empty;
    public string GameName { get; set; } = string.Empty;
    public long GameStartTimestamp { get; set; }
    public string GameType { get; set; } = string.Empty;
    public string GameVersion { get; set; } = string.Empty;
    public int MapId { get; set; }
    public List<MatchParticipant> Participants { get; set; } = new();
    public string PlatformId { get; set; } = string.Empty;
    public int QueueId { get; set; }
    public List<MatchTeam> Teams { get; set; } = new();
    public string TournamentCode { get; set; } = string.Empty;
}

public class MatchParticipant
{
    public string Puuid { get; set; } = string.Empty;
    public int ParticipantId { get; set; }
    public string SummonerName { get; set; } = string.Empty;
    public string RiotIdGameName { get; set; } = string.Empty;
    public string RiotIdTagline { get; set; } = string.Empty;
    
    // Champion & Summoner Spells
    public int ChampionId { get; set; }
    public string ChampionName { get; set; } = string.Empty;
    public int ChampLevel { get; set; }
    public int Summoner1Id { get; set; }
    public int Summoner2Id { get; set; }
    
    // Team & Position
    public int TeamId { get; set; }
    public string TeamPosition { get; set; } = string.Empty; // TOP, JUNGLE, MIDDLE, BOTTOM, UTILITY
    public string IndividualPosition { get; set; } = string.Empty;
    
    // Core Stats
    public int Kills { get; set; }
    public int Deaths { get; set; }
    public int Assists { get; set; }
    public int TotalDamageDealtToChampions { get; set; }
    public int TotalDamageTaken { get; set; }
    public int TotalMinionsKilled { get; set; }
    public int NeutralMinionsKilled { get; set; }
    public int GoldEarned { get; set; }
    public int GoldSpent { get; set; }
    
    // Items
    public int Item0 { get; set; }
    public int Item1 { get; set; }
    public int Item2 { get; set; }
    public int Item3 { get; set; }
    public int Item4 { get; set; }
    public int Item5 { get; set; }
    public int Item6 { get; set; } // Trinket
    
    // Vision & Objectives
    public int VisionScore { get; set; }
    public int WardsPlaced { get; set; }
    public int WardsKilled { get; set; }
    public int DetectorWardsPlaced { get; set; }
    
    // Performance
    public bool FirstBloodKill { get; set; }
    public bool FirstTowerKill { get; set; }
    public int DoubleKills { get; set; }
    public int TripleKills { get; set; }
    public int QuadraKills { get; set; }
    public int PentaKills { get; set; }
    
    // Result
    public bool Win { get; set; }
    public bool GameEndedInEarlySurrender { get; set; }
    public bool GameEndedInSurrender { get; set; }
    
    // Calculated Properties
    public double KDA => Deaths == 0 ? (Kills + Assists) : Math.Round((double)(Kills + Assists) / Deaths, 2);
    public int TotalCS => TotalMinionsKilled + NeutralMinionsKilled;
    public string KDAString => $"{Kills}/{Deaths}/{Assists}";
}

public class MatchTeam
{
    public int TeamId { get; set; } // 100 = Blue, 200 = Red
    public bool Win { get; set; }
    public MatchObjectives? Objectives { get; set; }
}

public class MatchObjectives
{
    public MatchObjective? Baron { get; set; }
    public MatchObjective? Champion { get; set; }
    public MatchObjective? Dragon { get; set; }
    public MatchObjective? Inhibitor { get; set; }
    public MatchObjective? RiftHerald { get; set; }
    public MatchObjective? Tower { get; set; }
}

public class MatchObjective
{
    public bool First { get; set; }
    public int Kills { get; set; }
}

/// <summary>
/// Vereinfachtes Match-Modell für Player Profile
/// </summary>
public class PlayerMatchSummary
{
    public string MatchId { get; set; } = string.Empty;
    public DateTime GameDate { get; set; }
    public int GameDuration { get; set; } // in seconds
    public string GameMode { get; set; } = string.Empty;
    public int QueueId { get; set; }
    
    // Champion & Role
    public string ChampionName { get; set; } = string.Empty;
    public int ChampionId { get; set; }
    public string Position { get; set; } = string.Empty;
    
    // Stats
    public int Kills { get; set; }
    public int Deaths { get; set; }
    public int Assists { get; set; }
    public double KDA { get; set; }
    public int CS { get; set; }
    public int GoldEarned { get; set; }
    public int DamageDealt { get; set; }
    public int VisionScore { get; set; }
    
    // Items
    public List<int> Items { get; set; } = new();
    
    // Result
    public bool Win { get; set; }
    public bool IsPentaKill { get; set; }
    public bool IsQuadraKill { get; set; }
    
    // Helpers
    public string GameDurationFormatted => $"{GameDuration / 60}:{GameDuration % 60:D2}";
    public string KDAString => $"{Kills}/{Deaths}/{Assists}";
    public string ResultClass => Win ? "win" : "loss";
    public string QueueName => QueueId switch
    {
        420 => "Ranked Solo/Duo",
        440 => "Ranked Flex",
        450 => "ARAM",
        400 => "Normal Draft",
        430 => "Normal Blind",
        _ => "Custom"
    };
}

/// <summary>
/// Riot API Konfiguration
/// </summary>
public class RiotApiOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string Region { get; set; } = "euw1"; // Europe West Server
    public string RegionalRoute { get; set; } = "europe"; // Europe Regional Route (für Account-API)
    public int CacheExpirationMinutes { get; set; } = 60; // Cache-Zeit für Riot-Daten
}
/// <summary>
/// Aggregierte Match-Daten für Spieler-Profil (wie op.gg)
/// </summary>
public class PlayerMatchHistory
{
    public string GameName { get; set; } = string.Empty;
    public string TagLine { get; set; } = string.Empty;
    public string Puuid { get; set; } = string.Empty;
    public PlayerRiotData? CurrentStats { get; set; }
    public List<MatchSummary> RecentMatches { get; set; } = new();
    public Dictionary<string, ChampionStatsAggregate> ChampionStats { get; set; } = new();
    
    // Gesamt-Statistiken
    public int TotalGamesPlayed => RecentMatches.Count;
    public int TotalWins => RecentMatches.Count(m => m.Win);
    public int TotalLosses => RecentMatches.Count(m => !m.Win);
    public double OverallWinRate => TotalGamesPlayed > 0 ? Math.Round(TotalWins / (double)TotalGamesPlayed * 100, 1) : 0;
    public double AvgKDA => RecentMatches.Any() ? Math.Round(RecentMatches.Average(m => m.KDA), 2) : 0;
}

/// <summary>
/// Vereinfachte Match-Zusammenfassung für UI
/// </summary>
public class MatchSummary
{
    public string MatchId { get; set; } = string.Empty;
    public DateTime GameDate { get; set; }
    public int GameDurationSeconds { get; set; }
    public string GameMode { get; set; } = string.Empty;
    public int QueueId { get; set; }
    
    public string ChampionName { get; set; } = string.Empty;
    public int ChampionId { get; set; }
    public int ChampLevel { get; set; }
    
    public int Kills { get; set; }
    public int Deaths { get; set; }
    public int Assists { get; set; }
    public double KDA { get; set; }
    
    public int TotalCS { get; set; }
    public double CSPerMin { get; set; }
    public int GoldEarned { get; set; }
    public int TotalDamage { get; set; }
    
    public bool Win { get; set; }
    public string TeamPosition { get; set; } = string.Empty;
    
    public int[] Items { get; set; } = new int[7];
    
    public string GameDurationFormatted => TimeSpan.FromSeconds(GameDurationSeconds).ToString(@"mm\:ss");
    public string QueueName => GetQueueName(QueueId);
    
    private static string GetQueueName(int queueId) => queueId switch
    {
        420 => "Ranked Solo/Duo",
        440 => "Ranked Flex",
        400 => "Normal Draft",
        430 => "Normal Blind",
        450 => "ARAM",
        _ => "Custom"
    };
}

/// <summary>
/// Champion-Statistiken aggregiert
/// </summary>
public class ChampionStatsAggregate
{
    public string ChampionName { get; set; } = string.Empty;
    public int ChampionId { get; set; }
    public int GamesPlayed { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public double WinRate => GamesPlayed > 0 ? Math.Round(Wins / (double)GamesPlayed * 100, 1) : 0;
    
    public int TotalKills { get; set; }
    public int TotalDeaths { get; set; }
    public int TotalAssists { get; set; }
    public double AvgKills => GamesPlayed > 0 ? Math.Round(TotalKills / (double)GamesPlayed, 1) : 0;
    public double AvgDeaths => GamesPlayed > 0 ? Math.Round(TotalDeaths / (double)GamesPlayed, 1) : 0;
    public double AvgAssists => GamesPlayed > 0 ? Math.Round(TotalAssists / (double)GamesPlayed, 1) : 0;
    public double AvgKDA => GamesPlayed > 0 && TotalDeaths > 0 
        ? Math.Round((TotalKills + TotalAssists) / (double)TotalDeaths / GamesPlayed, 2) 
        : (TotalKills + TotalAssists);
    
    public int TotalCS { get; set; }
    public double AvgCS => GamesPlayed > 0 ? Math.Round(TotalCS / (double)GamesPlayed, 1) : 0;
    
    public long TotalGold { get; set; }
    public double AvgGold => GamesPlayed > 0 ? Math.Round(TotalGold / (double)GamesPlayed, 0) : 0;
}