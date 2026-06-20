using Microsoft.AspNetCore.Mvc;
using BreakerTournament.Services;
using BreakerTournament.Models;
using BreakerTournament.Data;
using Microsoft.EntityFrameworkCore;

namespace BreakerTournament.Controllers;

/// <summary>
/// Controller für Spieler-Profile mit Riot Games Integration
/// </summary>
public class PlayerProfileController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IRiotApiService _riotApiService;
    private readonly ILogger<PlayerProfileController> _logger;

    public PlayerProfileController(
        ApplicationDbContext context,
        IRiotApiService riotApiService,
        ILogger<PlayerProfileController> logger)
    {
        _context = context;
        _riotApiService = riotApiService;
        _logger = logger;
    }

    /// <summary>
    /// Spieler-Profil anzeigen (ähnlich wie OP.GG)
    /// </summary>
    [HttpGet]
    [Route("PlayerProfile/{id}")]
    public async Task<IActionResult> Index(int id)
    {
        var player = await _context.Players
            .Include(p => p.Team)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (player == null)
        {
            TempData["ErrorMessage"] = "Spieler nicht gefunden";
            return RedirectToAction("Index", "Teams");
        }

        // Wenn RiotId nicht vorhanden, zeige nur Basic Info
        if (string.IsNullOrEmpty(player.RiotId))
        {
            ViewBag.NoRiotId = true;
            return View(player);
        }

        // Parse Riot ID
        var parts = player.RiotId.Split('#');
        if (parts.Length != 2)
        {
            ViewBag.InvalidRiotId = true;
            return View(player);
        }

        try
        {
            // Riot Daten abrufen (nutzt Cache wenn vorhanden)
            var riotData = await _riotApiService.GetPlayerDataAsync(parts[0], parts[1]);
            
            if (riotData != null)
            {
                ViewBag.RiotData = riotData;
                
                // Match History abrufen (nur Ranked Solo/Duo)
                if (!string.IsNullOrEmpty(riotData.Puuid))
                {
                    var matchHistory = await _riotApiService.GetPlayerMatchHistoryAsync(riotData.Puuid, 20, 420);
                    ViewBag.MatchHistory = matchHistory;
                }
            }
            else
            {
                ViewBag.RiotDataUnavailable = true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Laden der Riot-Daten für Spieler {PlayerId}", id);
            ViewBag.RiotError = true;
        }

        return View(player);
    }

    /// <summary>
    /// Suche nach Spielern (Riot ID oder Display Name)
    /// </summary>
    [HttpGet]
    [Route("PlayerProfile/SearchInDatabase")]
    public async Task<IActionResult> SearchInDatabase(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return View(new List<Player>());
        }

        var players = await _context.Players
            .Include(p => p.Team)
            .Where(p => p.RiotId.Contains(query) || p.DisplayName.Contains(query))
            .Take(20)
            .ToListAsync();

        return View(players);
    }

    /// <summary>
    /// Live-Suche nach Riot Account (für Verification)
    /// </summary>
    [HttpGet]
    [Route("PlayerProfile/LookupRiotAccount")]
    public async Task<IActionResult> LookupRiotAccount(string gameName, string tagLine)
    {
        if (string.IsNullOrWhiteSpace(gameName) || string.IsNullOrWhiteSpace(tagLine))
        {
            return Json(new { success = false, message = "Game Name und Tag Line erforderlich" });
        }

        try
        {
            var riotData = await _riotApiService.GetPlayerDataAsync(gameName, tagLine);
            
            if (riotData == null)
            {
                return Json(new { success = false, message = "Riot Account nicht gefunden" });
            }

            return Json(new 
            { 
                success = true, 
                data = new 
                {
                    riotData.Puuid,
                    riotData.SummonerId,
                    riotData.GameName,
                    riotData.TagLine,
                    riotData.SummonerLevel,
                    riotData.ProfileIconId,
                    riotData.SoloQueueFullRank,
                    riotData.FlexQueueFullRank,
                    riotData.SoloQueueWins,
                    riotData.SoloQueueLosses
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler bei Riot Account Lookup: {GameName}#{TagLine}", gameName, tagLine);
            return Json(new { success = false, message = "Fehler bei der Riot API Abfrage" });
        }
    }

    /// <summary>
    /// Force Refresh der Riot-Daten für einen Spieler
    /// </summary>
    [HttpPost]
    [Route("PlayerProfile/{id}/Refresh")]
    public async Task<IActionResult> RefreshRiotData(int id)
    {
        var player = await _context.Players.FindAsync(id);
        
        if (player == null || string.IsNullOrEmpty(player.RiotId))
        {
            return Json(new { success = false, message = "Spieler oder Riot ID nicht gefunden" });
        }

        var parts = player.RiotId.Split('#');
        if (parts.Length != 2)
        {
            return Json(new { success = false, message = "Ungültige Riot ID" });
        }

        try
        {
            // Cache invalidieren
            _riotApiService.ClearPlayerCache(parts[0], parts[1]);
            
            // Neue Daten abrufen
            var riotData = await _riotApiService.GetPlayerDataAsync(parts[0], parts[1]);
            
            if (riotData != null)
            {
                // Spieler-Daten aktualisieren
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
                
                return Json(new { success = true, message = "Riot-Daten erfolgreich aktualisiert" });
            }
            
            return Json(new { success = false, message = "Riot-Daten konnten nicht abgerufen werden" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Aktualisieren der Riot-Daten für Spieler {PlayerId}", id);
            return Json(new { success = false, message = "Fehler beim Aktualisieren der Daten" });
        }
    }
    
    /// <summary>
    /// Öffentliches Spieler-Profil mit Match History (wie op.gg)
    /// </summary>
    [HttpGet("/profile/{gameName}/{tagLine}")]
    public async Task<IActionResult> Profile(string gameName, string tagLine)
    {
        if (string.IsNullOrEmpty(gameName) || string.IsNullOrEmpty(tagLine))
        {
            TempData["ErrorMessage"] = "Ungültige Riot ID";
            return RedirectToAction("Index", "Home");
        }

        try
        {
            // Hole komplette Spielerdaten von Riot API
            var playerData = await _riotApiService.GetPlayerDataAsync(gameName, tagLine);
            if (playerData == null)
            {
                TempData["ErrorMessage"] = $"Spieler {gameName}#{tagLine} nicht gefunden";
                return RedirectToAction("Index", "Home");
            }

            // Hole Match History (letzte 20 Spiele)
            var matchHistory = await _riotApiService.GetPlayerMatchHistoryAsync(playerData.Puuid, count: 20);

            // Aggregiere Champion-Statistiken
            var championStats = matchHistory
                .GroupBy(m => m.ChampionName)
                .ToDictionary(
                    g => g.Key,
                    g => new ChampionStatsAggregate
                    {
                        ChampionName = g.Key,
                        ChampionId = g.First().ChampionId,
                        GamesPlayed = g.Count(),
                        Wins = g.Count(m => m.Win),
                        Losses = g.Count(m => !m.Win),
                        TotalKills = g.Sum(m => m.Kills),
                        TotalDeaths = g.Sum(m => m.Deaths),
                        TotalAssists = g.Sum(m => m.Assists),
                        TotalCS = g.Sum(m => m.CS),
                        TotalGold = g.Sum(m => m.GoldEarned)
                    }
                );

            var viewModel = new PlayerMatchHistory
            {
                GameName = gameName,
                TagLine = tagLine,
                Puuid = playerData.Puuid,
                CurrentStats = playerData,
                RecentMatches = matchHistory.Select(m => new MatchSummary
                {
                    MatchId = m.MatchId,
                    GameDate = m.GameDate,
                    GameDurationSeconds = m.GameDuration,
                    GameMode = m.GameMode,
                    QueueId = m.QueueId,
                    ChampionName = m.ChampionName,
                    ChampionId = m.ChampionId,
                    ChampLevel = 0, // PlayerMatchSummary hat kein ChampLevel
                    Kills = m.Kills,
                    Deaths = m.Deaths,
                    Assists = m.Assists,
                    KDA = m.KDA,
                    TotalCS = m.CS,
                    CSPerMin = m.GameDuration > 0 ? Math.Round(m.CS / (m.GameDuration / 60.0), 1) : 0,
                    GoldEarned = m.GoldEarned,
                    TotalDamage = m.DamageDealt,
                    Win = m.Win,
                    TeamPosition = m.Position,
                    Items = m.Items.Count >= 7 ? m.Items.Take(7).ToArray() : m.Items.Concat(Enumerable.Repeat(0, 7 - m.Items.Count)).ToArray()
                }).ToList(),
                ChampionStats = championStats
            };

            ViewData["Title"] = $"{gameName}#{tagLine} - Spieler-Profil";
            return View("Index", viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Laden des Spieler-Profils: {GameName}#{TagLine}", gameName, tagLine);
            TempData["ErrorMessage"] = "Fehler beim Laden des Profils. Bitte versuche es später erneut.";
            return RedirectToAction("Index", "Home");
        }
    }
    
    /// <summary>
    /// Suche nach Spieler-Profil via Riot ID
    /// </summary>
    [HttpPost("/profile/search")]
    public IActionResult SearchProfile(string riotId)
    {
        if (string.IsNullOrWhiteSpace(riotId))
        {
            TempData["ErrorMessage"] = "Bitte gib eine Riot ID ein (z.B. Faker#KR1)";
            return RedirectToAction("Index", "Home");
        }

        var parts = riotId.Split('#');
        if (parts.Length != 2)
        {
            TempData["ErrorMessage"] = "Ungültige Riot ID Format. Verwende: GameName#TAG";
            return RedirectToAction("Index", "Home");
        }

        return RedirectToAction(nameof(Profile), new { gameName = parts[0].Trim(), tagLine = parts[1].Trim() });
    }
}
