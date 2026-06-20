namespace BreakerTournament.Services;

using BreakerTournament.Models;

/// <summary>
/// Service-Interface für Riot Games API Integration
/// </summary>
public interface IRiotApiService
{
    /// <summary>
    /// Ruft vollständige Spielerdaten von Riot API ab (mit Caching)
    /// </summary>
    /// <param name="gameName">Riot Game Name (ohne #Tag)</param>
    /// <param name="tagLine">Riot Tag Line (ohne #)</param>
    /// <returns>PlayerRiotData oder null wenn nicht gefunden</returns>
    Task<PlayerRiotData?> GetPlayerDataAsync(string gameName, string tagLine);
    
    /// <summary>
    /// Ruft Account-Informationen anhand Riot ID ab
    /// </summary>
    Task<RiotAccount?> GetAccountByRiotIdAsync(string gameName, string tagLine);
    
    /// <summary>
    /// Ruft Summoner-Informationen anhand PUUID ab
    /// </summary>
    Task<RiotSummoner?> GetSummonerByPuuidAsync(string puuid);
    
    /// <summary>
    /// Ruft Ranked-Informationen für einen Summoner ab
    /// </summary>
    Task<List<RiotLeagueEntry>> GetLeagueEntriesAsync(string summonerId);
    
    /// <summary>
    /// Ruft Top Champion Masteries für einen Summoner ab
    /// </summary>
    /// <param name="puuid">PUUID des Spielers</param>
    /// <param name="count">Anzahl der Champions (Standard: 3)</param>
    Task<List<RiotChampionMastery>> GetTopChampionMasteriesAsync(string puuid, int count = 3);
    
    /// <summary>
    /// Ruft Match-IDs für einen Spieler ab (Match-V5)
    /// </summary>
    /// <param name="puuid">PUUID des Spielers</param>
    /// <param name="count">Anzahl der Matches (Standard: 20, Max: 100)</param>
    /// <param name="queueId">Queue-Filter (420=Ranked Solo, 440=Ranked Flex, null=alle)</param>
    Task<List<string>> GetMatchIdsAsync(string puuid, int count = 20, int? queueId = null);
    
    /// <summary>
    /// Ruft detaillierte Match-Informationen ab
    /// </summary>
    Task<RiotMatch?> GetMatchDetailsAsync(string matchId);
    
    /// <summary>
    /// Ruft Match History für einen Spieler ab (vereinfachtes Modell)
    /// </summary>
    Task<List<PlayerMatchSummary>> GetPlayerMatchHistoryAsync(string puuid, int count = 20, int? queueId = null);
    
    /// <summary>
    /// Invalidiert den Cache für einen Spieler (erzwingt Refresh)
    /// </summary>
    void ClearPlayerCache(string gameName, string tagLine);
    
    /// <summary>
    /// Prüft ob der API-Service konfiguriert und bereit ist
    /// </summary>
    bool IsConfigured();
}
