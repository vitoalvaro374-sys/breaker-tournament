namespace BreakerTournament.Services;

using BreakerTournament.Data;
using BreakerTournament.Models;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Hilfs-Service zum Aktualisieren von Riot-Daten für Spieler
/// </summary>
public class PlayerRiotDataUpdater
{
    private readonly ApplicationDbContext _context;
    private readonly IRiotApiService _riotApi;
    private readonly ILogger<PlayerRiotDataUpdater> _logger;
    
    public PlayerRiotDataUpdater(
        ApplicationDbContext context,
        IRiotApiService riotApi,
        ILogger<PlayerRiotDataUpdater> logger)
    {
        _context = context;
        _riotApi = riotApi;
        _logger = logger;
    }
    
    /// <summary>
    /// Aktualisiert Riot-Daten für einen einzelnen Spieler
    /// </summary>
    public async Task<bool> UpdatePlayerRiotDataAsync(Player player)
    {
        if (!_riotApi.IsConfigured())
        {
            _logger.LogWarning("Riot API nicht konfiguriert - überspringe Update für {DisplayName}", player.DisplayName);
            return false;
        }
        
        // RiotId parsen (Format: "GameName#TAG")
        var parts = player.RiotId.Split('#', 2);
        if (parts.Length != 2)
        {
            _logger.LogWarning("Ungültige Riot-ID für Spieler {DisplayName}: {RiotId}", player.DisplayName, player.RiotId);
            return false;
        }
        
        var gameName = parts[0].Trim();
        var tagLine = parts[1].Trim();
        
        try
        {
            var riotData = await _riotApi.GetPlayerDataAsync(gameName, tagLine);
            
            if (riotData == null)
            {
                _logger.LogWarning("Keine Riot-Daten gefunden für {GameName}#{TagLine}", gameName, tagLine);
                return false;
            }
            
            // Daten in Player-Entity übertragen
            player.RiotPuuid = riotData.Puuid;
            player.RiotSummonerId = riotData.SummonerId;
            player.SummonerLevel = riotData.SummonerLevel;
            player.ProfileIconId = riotData.ProfileIconId;
            
            player.SoloQueueTier = riotData.SoloQueueTier;
            player.SoloQueueRank = riotData.SoloQueueRank;
            player.SoloQueueLP = riotData.SoloQueueLP;
            player.SoloQueueWins = riotData.SoloQueueWins;
            player.SoloQueueLosses = riotData.SoloQueueLosses;
            
            player.FlexQueueTier = riotData.FlexQueueTier;
            player.FlexQueueRank = riotData.FlexQueueRank;
            player.FlexQueueLP = riotData.FlexQueueLP;
            player.FlexQueueWins = riotData.FlexQueueWins;
            player.FlexQueueLosses = riotData.FlexQueueLosses;
            
            player.RiotDataLastUpdated = DateTime.UtcNow;
            
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Riot-Daten aktualisiert für {DisplayName} ({RiotId}) - Rank: {Rank}", 
                player.DisplayName, player.RiotId, player.SoloQueueFullRank);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Aktualisieren der Riot-Daten für {DisplayName} ({RiotId})", 
                player.DisplayName, player.RiotId);
            return false;
        }
    }
    
    /// <summary>
    /// Aktualisiert Riot-Daten für alle Spieler eines Teams
    /// </summary>
    public async Task<(int Success, int Failed)> UpdateTeamPlayersRiotDataAsync(int teamId)
    {
        var team = await _context.Teams
            .Include(t => t.Players)
            .FirstOrDefaultAsync(t => t.Id == teamId);
        
        if (team == null)
        {
            _logger.LogWarning("Team mit ID {TeamId} nicht gefunden", teamId);
            return (0, 0);
        }
        
        _logger.LogInformation("Aktualisiere Riot-Daten für Team {TeamName} ({PlayerCount} Spieler)", 
            team.TeamName, team.Players.Count);
        
        int success = 0;
        int failed = 0;
        
        foreach (var player in team.Players)
        {
            var result = await UpdatePlayerRiotDataAsync(player);
            if (result)
                success++;
            else
                failed++;
            
            // Kleine Pause zwischen Requests, um Rate-Limiting zu vermeiden
            await Task.Delay(100);
        }
        
        _logger.LogInformation("Riot-Daten Update für Team {TeamName} abgeschlossen: {Success} erfolgreich, {Failed} fehlgeschlagen", 
            team.TeamName, success, failed);
        
        return (success, failed);
    }
    
    /// <summary>
    /// Aktualisiert Riot-Daten für alle Spieler aller Teams
    /// </summary>
    public async Task<(int Success, int Failed)> UpdateAllPlayersRiotDataAsync()
    {
        var players = await _context.Players.ToListAsync();
        
        _logger.LogInformation("Aktualisiere Riot-Daten für {PlayerCount} Spieler", players.Count);
        
        int success = 0;
        int failed = 0;
        
        foreach (var player in players)
        {
            var result = await UpdatePlayerRiotDataAsync(player);
            if (result)
                success++;
            else
                failed++;
            
            // Kleine Pause zwischen Requests
            await Task.Delay(100);
        }
        
        _logger.LogInformation("Globales Riot-Daten Update abgeschlossen: {Success} erfolgreich, {Failed} fehlgeschlagen", 
            success, failed);
        
        return (success, failed);
    }
    
    /// <summary>
    /// Prüft ob Riot-Daten veraltet sind (älter als 1 Stunde)
    /// </summary>
    public bool IsRiotDataStale(Player player, int maxAgeMinutes = 60)
    {
        if (player.RiotDataLastUpdated == null)
            return true;
        
        return (DateTime.UtcNow - player.RiotDataLastUpdated.Value).TotalMinutes > maxAgeMinutes;
    }
}
