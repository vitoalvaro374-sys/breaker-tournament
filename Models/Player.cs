using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

public class Player
{
    public int Id { get; set; }
    
    /// <summary>
    /// Optional: Verknüpfung zu User-Account (für Spieler-Profile)
    /// </summary>
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }
    
    [Required(ErrorMessage = "Anzeigename ist erforderlich")]
    [StringLength(100)]
    public string DisplayName { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Riot-ID ist erforderlich (Format: Name#TAG)")]
    [StringLength(100)]
    public string RiotId { get; set; } = string.Empty;
    
    public PlayerPosition Position { get; set; }
    
    public bool IsSubstitute { get; set; }
    
    public int TeamId { get; set; }
    
    public Team Team { get; set; } = null!;
    
    // Riot API Daten (gecacht in DB)
    [StringLength(78)] // PUUID ist 78 Zeichen lang
    public string? RiotPuuid { get; set; }
    
    [StringLength(100)]
    public string? RiotSummonerId { get; set; }
    
    public int? SummonerLevel { get; set; }
    
    public int? ProfileIconId { get; set; }
    
    // Solo/Duo Queue Ranked
    [StringLength(20)]
    public string? SoloQueueTier { get; set; } // IRON, BRONZE, SILVER, GOLD, PLATINUM, EMERALD, DIAMOND, MASTER, GRANDMASTER, CHALLENGER
    
    [StringLength(4)]
    public string? SoloQueueRank { get; set; } // I, II, III, IV
    
    public int? SoloQueueLP { get; set; }
    
    public int? SoloQueueWins { get; set; }
    
    public int? SoloQueueLosses { get; set; }
    
    // Flex Queue Ranked
    [StringLength(20)]
    public string? FlexQueueTier { get; set; }
    
    [StringLength(4)]
    public string? FlexQueueRank { get; set; }
    
    public int? FlexQueueLP { get; set; }
    
    public int? FlexQueueWins { get; set; }
    
    public int? FlexQueueLosses { get; set; }
    
    // Letztes Update der Riot-Daten
    public DateTime? RiotDataLastUpdated { get; set; }
    
    // Helper Properties
    public string SoloQueueFullRank => 
        string.IsNullOrEmpty(SoloQueueTier) 
            ? "Unranked" 
            : (SoloQueueTier == "MASTER" || SoloQueueTier == "GRANDMASTER" || SoloQueueTier == "CHALLENGER")
                ? $"{FormatTierName(SoloQueueTier)} {SoloQueueLP ?? 0} LP"
                : $"{FormatTierName(SoloQueueTier)} {SoloQueueRank}";
    
    public int SoloQueueTotalGames => (SoloQueueWins ?? 0) + (SoloQueueLosses ?? 0);
    
    public double SoloQueueWinRate => SoloQueueTotalGames > 0 
        ? (double)(SoloQueueWins ?? 0) / SoloQueueTotalGames * 100 
        : 0;
    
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
}

public enum PlayerPosition
{
    Top,
    Jungle,
    Mid,
    ADC,
    Support
}
