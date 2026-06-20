namespace BreakerTournament.Services;

using BreakerTournament.Models;
using Microsoft.Extensions.Options;
using System.Net.Http;
using System.Net.Http.Json;
using System.Collections.Concurrent;

/// <summary>
/// Service für Riot Games API Integration
/// Dokumentation: https://developer.riotgames.com/apis
/// </summary>
public class RiotApiService : IRiotApiService
{
    private readonly HttpClient _httpClient;
    private readonly RiotApiOptions _options;
    private readonly ILogger<RiotApiService> _logger;
    
    // In-Memory Cache für Spielerdaten (Key: "GameName#TagLine")
    private static readonly ConcurrentDictionary<string, (PlayerRiotData Data, DateTime Expiry)> _playerCache = new();
    
    public RiotApiService(
        HttpClient httpClient,
        IOptions<RiotApiOptions> options,
        ILogger<RiotApiService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
        
        // API-Key im Header setzen
        if (!string.IsNullOrEmpty(_options.ApiKey))
        {
            _httpClient.DefaultRequestHeaders.Add("X-Riot-Token", _options.ApiKey);
        }
    }
    
    public bool IsConfigured()
    {
        return !string.IsNullOrEmpty(_options.ApiKey) && !_options.ApiKey.Contains("YOUR_");
    }
    
    public async Task<PlayerRiotData?> GetPlayerDataAsync(string gameName, string tagLine)
    {
        if (!IsConfigured())
        {
            _logger.LogWarning("Riot API nicht konfiguriert - API-Key fehlt");
            return null;
        }
        
        var cacheKey = $"{gameName}#{tagLine}".ToLower();
        
        // Cache-Check
        if (_playerCache.TryGetValue(cacheKey, out var cached))
        {
            if (cached.Expiry > DateTime.UtcNow)
            {
                _logger.LogDebug("Returning cached Riot data for {RiotId}", cacheKey);
                return cached.Data;
            }
            else
            {
                _playerCache.TryRemove(cacheKey, out _);
            }
        }
        
        try
        {
            // 1. Account abrufen (PUUID holen)
            var account = await GetAccountByRiotIdAsync(gameName, tagLine);
            if (account == null)
            {
                _logger.LogWarning("Riot Account nicht gefunden: {GameName}#{TagLine}", gameName, tagLine);
                return null;
            }
            
            // 2. Summoner-Details abrufen
            var summoner = await GetSummonerByPuuidAsync(account.Puuid);
            if (summoner == null)
            {
                _logger.LogWarning("Summoner nicht gefunden für PUUID: {Puuid}", account.Puuid);
                return null;
            }
            
            // 3. Ranked-Daten abrufen
            var leagueEntries = await GetLeagueEntriesAsync(summoner.Id);
            
            // Daten kombinieren
            var playerData = new PlayerRiotData
            {
                Puuid = account.Puuid,
                SummonerId = summoner.Id,
                GameName = account.GameName,
                TagLine = account.TagLine,
                SummonerLevel = summoner.SummonerLevel,
                ProfileIconId = summoner.ProfileIconId,
                LastUpdated = DateTime.UtcNow
            };
            
            // Solo/Duo Queue Daten
            var soloEntry = leagueEntries.FirstOrDefault(e => e.QueueType == "RANKED_SOLO_5x5");
            if (soloEntry != null)
            {
                playerData.SoloQueueTier = soloEntry.Tier;
                playerData.SoloQueueRank = soloEntry.Rank;
                playerData.SoloQueueLP = soloEntry.LeaguePoints;
                playerData.SoloQueueWins = soloEntry.Wins;
                playerData.SoloQueueLosses = soloEntry.Losses;
            }
            
            // Flex Queue Daten
            var flexEntry = leagueEntries.FirstOrDefault(e => e.QueueType == "RANKED_FLEX_SR");
            if (flexEntry != null)
            {
                playerData.FlexQueueTier = flexEntry.Tier;
                playerData.FlexQueueRank = flexEntry.Rank;
                playerData.FlexQueueLP = flexEntry.LeaguePoints;
                playerData.FlexQueueWins = flexEntry.Wins;
                playerData.FlexQueueLosses = flexEntry.Losses;
            }
            
            // In Cache speichern
            var expiry = DateTime.UtcNow.AddMinutes(_options.CacheExpirationMinutes);
            _playerCache[cacheKey] = (playerData, expiry);
            
            _logger.LogInformation("Riot-Daten erfolgreich geladen für {RiotId} - Rank: {Rank}", 
                playerData.RiotId, playerData.SoloQueueFullRank);
            
            return playerData;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP-Fehler beim Abrufen von Riot-Daten für {GameName}#{TagLine}", gameName, tagLine);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Abrufen von Riot-Daten für {GameName}#{TagLine}", gameName, tagLine);
            return null;
        }
    }
    
    public async Task<RiotAccount?> GetAccountByRiotIdAsync(string gameName, string tagLine)
    {
        try
        {
            var url = $"https://{_options.RegionalRoute}.api.riotgames.com/riot/account/v1/accounts/by-riot-id/{Uri.EscapeDataString(gameName)}/{Uri.EscapeDataString(tagLine)}";
            _logger.LogDebug("Calling Riot API: {Url}", url);
            
            var response = await _httpClient.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Riot API Account-Abfrage fehlgeschlagen: {StatusCode} - {GameName}#{TagLine}", 
                    response.StatusCode, gameName, tagLine);
                return null;
            }
            
            return await response.Content.ReadFromJsonAsync<RiotAccount>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler bei Account-Abfrage: {GameName}#{TagLine}", gameName, tagLine);
            return null;
        }
    }
    
    public async Task<RiotSummoner?> GetSummonerByPuuidAsync(string puuid)
    {
        try
        {
            var url = $"https://{_options.Region}.api.riotgames.com/lol/summoner/v4/summoners/by-puuid/{puuid}";
            _logger.LogDebug("Calling Riot API: {Url}", url);
            
            var response = await _httpClient.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Riot API Summoner-Abfrage fehlgeschlagen: {StatusCode} - PUUID: {Puuid}", 
                    response.StatusCode, puuid);
                return null;
            }
            
            return await response.Content.ReadFromJsonAsync<RiotSummoner>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler bei Summoner-Abfrage für PUUID: {Puuid}", puuid);
            return null;
        }
    }
    
    public async Task<List<RiotLeagueEntry>> GetLeagueEntriesAsync(string summonerId)
    {
        try
        {
            var url = $"https://{_options.Region}.api.riotgames.com/lol/league/v4/entries/by-summoner/{summonerId}";
            _logger.LogDebug("Calling Riot API: {Url}", url);
            
            var response = await _httpClient.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Riot API League-Abfrage fehlgeschlagen: {StatusCode} - SummonerId: {SummonerId}", 
                    response.StatusCode, summonerId);
                return new List<RiotLeagueEntry>();
            }
            
            var entries = await response.Content.ReadFromJsonAsync<List<RiotLeagueEntry>>();
            return entries ?? new List<RiotLeagueEntry>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler bei League-Abfrage für SummonerId: {SummonerId}", summonerId);
            return new List<RiotLeagueEntry>();
        }
    }
    
    public async Task<List<RiotChampionMastery>> GetTopChampionMasteriesAsync(string puuid, int count = 3)
    {
        try
        {
            var url = $"https://{_options.Region}.api.riotgames.com/lol/champion-mastery/v4/champion-masteries/by-puuid/{puuid}/top?count={count}";
            _logger.LogDebug("Calling Riot API: {Url}", url);
            
            var response = await _httpClient.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Riot API Champion-Mastery-Abfrage fehlgeschlagen: {StatusCode} - PUUID: {Puuid}", 
                    response.StatusCode, puuid);
                return new List<RiotChampionMastery>();
            }
            
            var masteries = await response.Content.ReadFromJsonAsync<List<RiotChampionMastery>>();
            return masteries ?? new List<RiotChampionMastery>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler bei Champion-Mastery-Abfrage für PUUID: {Puuid}", puuid);
            return new List<RiotChampionMastery>();
        }
    }
    
    public void ClearPlayerCache(string gameName, string tagLine)
    {
        var cacheKey = $"{gameName}#{tagLine}".ToLower();
        _playerCache.TryRemove(cacheKey, out _);
        _logger.LogInformation("Cache gelöscht für {RiotId}", cacheKey);
    }
    
    public async Task<List<string>> GetMatchIdsAsync(string puuid, int count = 20, int? queueId = null)
    {
        try
        {
            count = Math.Min(count, 100); // API limit
            var queueFilter = queueId.HasValue ? $"&queue={queueId.Value}" : "";
            var url = $"https://{_options.RegionalRoute}.api.riotgames.com/lol/match/v5/matches/by-puuid/{puuid}/ids?start=0&count={count}{queueFilter}";
            
            _logger.LogDebug("Calling Riot API: {Url}", url);
            
            var response = await _httpClient.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Riot API Match-IDs-Abfrage fehlgeschlagen: {StatusCode} - PUUID: {Puuid}", 
                    response.StatusCode, puuid);
                return new List<string>();
            }
            
            var matchIds = await response.Content.ReadFromJsonAsync<List<string>>();
            return matchIds ?? new List<string>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler bei Match-IDs-Abfrage für PUUID: {Puuid}", puuid);
            return new List<string>();
        }
    }
    
    public async Task<RiotMatch?> GetMatchDetailsAsync(string matchId)
    {
        try
        {
            var url = $"https://{_options.RegionalRoute}.api.riotgames.com/lol/match/v5/matches/{matchId}";
            _logger.LogDebug("Calling Riot API: {Url}", url);
            
            var response = await _httpClient.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Riot API Match-Details-Abfrage fehlgeschlagen: {StatusCode} - MatchId: {MatchId}", 
                    response.StatusCode, matchId);
                return null;
            }
            
            return await response.Content.ReadFromJsonAsync<RiotMatch>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler bei Match-Details-Abfrage für MatchId: {MatchId}", matchId);
            return null;
        }
    }
    
    public async Task<List<PlayerMatchSummary>> GetPlayerMatchHistoryAsync(string puuid, int count = 20, int? queueId = null)
    {
        try
        {
            var matchIds = await GetMatchIdsAsync(puuid, count, queueId);
            var matches = new List<PlayerMatchSummary>();
            
            foreach (var matchId in matchIds)
            {
                // Rate limiting - 100ms delay zwischen Requests
                await Task.Delay(100);
                
                var matchDetails = await GetMatchDetailsAsync(matchId);
                if (matchDetails == null) continue;
                
                // Finde den Participant mit der gesuchten PUUID
                var participant = matchDetails.Info.Participants.FirstOrDefault(p => p.Puuid == puuid);
                if (participant == null) continue;
                
                var summary = new PlayerMatchSummary
                {
                    MatchId = matchId,
                    GameDate = DateTimeOffset.FromUnixTimeMilliseconds(matchDetails.Info.GameStartTimestamp).DateTime,
                    GameDuration = (int)matchDetails.Info.GameDuration,
                    GameMode = matchDetails.Info.GameMode,
                    QueueId = matchDetails.Info.QueueId,
                    
                    ChampionName = participant.ChampionName,
                    ChampionId = participant.ChampionId,
                    Position = participant.TeamPosition,
                    
                    Kills = participant.Kills,
                    Deaths = participant.Deaths,
                    Assists = participant.Assists,
                    KDA = participant.KDA,
                    CS = participant.TotalCS,
                    GoldEarned = participant.GoldEarned,
                    DamageDealt = participant.TotalDamageDealtToChampions,
                    VisionScore = participant.VisionScore,
                    
                    Items = new List<int> 
                    { 
                        participant.Item0, participant.Item1, participant.Item2, 
                        participant.Item3, participant.Item4, participant.Item5, 
                        participant.Item6 
                    },
                    
                    Win = participant.Win,
                    IsPentaKill = participant.PentaKills > 0,
                    IsQuadraKill = participant.QuadraKills > 0
                };
                
                matches.Add(summary);
            }
            
            return matches;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler bei Match-History-Abfrage für PUUID: {Puuid}", puuid);
            return new List<PlayerMatchSummary>();
        }
    }
}
