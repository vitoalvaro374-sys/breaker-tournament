using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using BreakerTournament.Services;
using BreakerTournament.Models;
using BreakerTournament.ViewModels;
using BreakerTournament.Data;
using Microsoft.EntityFrameworkCore;

namespace BreakerTournament.Controllers;

public class TeamsController : Controller
{
    private readonly ITeamService _teamService;
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<TeamsController> _logger;
    private readonly PlayerRiotDataUpdater _riotUpdater;

    public TeamsController(
        ITeamService teamService, 
        ApplicationDbContext context,
        IWebHostEnvironment environment,
        ILogger<TeamsController> logger,
        PlayerRiotDataUpdater riotUpdater)
    {
        _teamService = teamService;
        _context = context;
        _environment = environment;
        _logger = logger;
        _riotUpdater = riotUpdater;
    }

    public async Task<IActionResult> Index(string? search, string? status)
    {
        var isAdmin = User.Identity?.IsAuthenticated ?? false;
        
        // Basis-Query
        var query = _context.Teams
            .Include(t => t.Players)
            .AsQueryable();

        // Filter nach Status (nur für Admins)
        if (isAdmin && !string.IsNullOrWhiteSpace(status))
        {
            if (Enum.TryParse<RegistrationStatus>(status, out var statusEnum))
            {
                query = query.Where(t => t.Status == statusEnum);
            }
        }
        else
        {
            // Öffentlich: Nur bestätigte Teams
            query = query.Where(t => t.Status == RegistrationStatus.Approved);
        }

        // Suchfilter
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.ToLower();
            query = query.Where(t => 
                t.TeamName.ToLower().Contains(search) || 
                t.Tag.ToLower().Contains(search));
        }

        // In ViewModel konvertieren
        var teams = await query
            .OrderBy(t => t.TeamName)
            .Select(t => new TeamListViewModel
            {
                Id = t.Id,
                TeamName = t.TeamName,
                Tag = t.Tag,
                LogoPath = t.LogoPath,
                CaptainName = t.CaptainName,
                PlayerCount = t.Players.Count,
                StatusDisplay = t.Status.ToString()
            })
            .ToListAsync();

        ViewBag.IsAdmin = isAdmin;
        ViewBag.CurrentSearch = search;
        ViewBag.CurrentStatus = status;

        return View(teams);
    }

    public IActionResult Register()
    {
        var model = new TeamRegistrationViewModel
        {
            MainPlayers = Enumerable.Range(0, 5).Select(_ => new PlayerRegistrationViewModel()).ToList(),
            SubstitutePlayers = new List<PlayerRegistrationViewModel>()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(TeamRegistrationViewModel model)
    {
        // Zusätzliche Validierungen
        if (ModelState.IsValid)
        {
            // 1. Prüfe, ob Teamname bereits existiert
            var existingTeam = await _context.Teams
                .FirstOrDefaultAsync(t => t.TeamName.ToLower() == model.TeamName.ToLower());
            
            if (existingTeam != null)
            {
                ModelState.AddModelError("TeamName", "Ein Team mit diesem Namen ist bereits registriert.");
            }

            // 2. Prüfe, ob Riot-IDs innerhalb des Teams eindeutig sind
            var allPlayers = model.MainPlayers.Concat(model.SubstitutePlayers).ToList();
            var riotIds = allPlayers.Select(p => p.RiotId?.ToLower()).Where(id => !string.IsNullOrWhiteSpace(id)).ToList();
            var duplicateRiotIds = riotIds.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            
            if (duplicateRiotIds.Any())
            {
                ModelState.AddModelError("", $"Folgende Riot-IDs kommen mehrfach vor: {string.Join(", ", duplicateRiotIds)}");
            }

            // 3. Validiere Teamlogo (falls vorhanden)
            string? logoPath = null;
            if (model.TeamLogo != null)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var extension = Path.GetExtension(model.TeamLogo.FileName).ToLowerInvariant();
                
                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError("TeamLogo", "Nur Bilddateien (.jpg, .jpeg, .png, .gif, .webp) sind erlaubt.");
                }
                
                // Begrenze Dateigröße auf 5 MB
                if (model.TeamLogo.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError("TeamLogo", "Die Datei ist zu groß. Maximale Größe: 5 MB.");
                }

                // Prüfe MIME-Type
                var allowedMimeTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
                if (!allowedMimeTypes.Contains(model.TeamLogo.ContentType.ToLowerInvariant()))
                {
                    ModelState.AddModelError("TeamLogo", "Ungültiger Dateityp.");
                }
            }

            // 4. Prüfe, ob genau 5 Hauptspieler vorhanden sind
            var validMainPlayers = model.MainPlayers.Where(p => 
                !string.IsNullOrWhiteSpace(p.DisplayName) && 
                !string.IsNullOrWhiteSpace(p.RiotId)).ToList();
            
            if (validMainPlayers.Count != 5)
            {
                ModelState.AddModelError("", "Es müssen genau 5 Hauptspieler angegeben werden.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Speichere Teamlogo
                    if (model.TeamLogo != null)
                    {
                        logoPath = await SaveTeamLogoAsync(model.TeamLogo);
                    }

                    // Erstelle Team-Entität
                    var team = new Team
                    {
                        TeamName = model.TeamName,
                        Tag = model.Tag.ToUpper(),
                        Description = model.Description,
                        CaptainName = model.CaptainName,
                        CaptainEmail = model.CaptainEmail,
                        DiscordName = model.CaptainDiscord,
                        LogoPath = logoPath,
                        Status = RegistrationStatus.Pending,
                        Players = new List<Player>()
                    };

                    // Füge Hauptspieler hinzu
                    foreach (var playerViewModel in validMainPlayers)
                    {
                        team.Players.Add(new Player
                        {
                            DisplayName = playerViewModel.DisplayName,
                            RiotId = playerViewModel.RiotId,
                            Position = playerViewModel.Position,
                            IsSubstitute = false
                        });
                    }

                    // Füge Ersatzspieler hinzu
                    var validSubPlayers = model.SubstitutePlayers.Where(p => 
                        !string.IsNullOrWhiteSpace(p.DisplayName) && 
                        !string.IsNullOrWhiteSpace(p.RiotId)).ToList();
                    
                    foreach (var playerViewModel in validSubPlayers)
                    {
                        team.Players.Add(new Player
                        {
                            DisplayName = playerViewModel.DisplayName,
                            RiotId = playerViewModel.RiotId,
                            Position = playerViewModel.Position,
                            IsSubstitute = true
                        });
                    }

                    await _teamService.CreateTeamAsync(team);
                    
                    _logger.LogInformation("Team '{TeamName}' erfolgreich registriert (ID: {TeamId})", team.TeamName, team.Id);
                    
                    return RedirectToAction("RegistrationSuccess", new { teamName = team.TeamName });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Fehler beim Registrieren des Teams '{TeamName}'", model.TeamName);
                    
                    // Lösche hochgeladenes Logo bei Fehler
                    if (!string.IsNullOrEmpty(logoPath))
                    {
                        DeleteTeamLogo(logoPath);
                    }
                    
                    ModelState.AddModelError("", "Ein Fehler ist aufgetreten. Bitte versuchen Sie es erneut.");
                }
            }
        }

        // Bei Fehler: Stelle sicher, dass Listen initialisiert sind
        if (model.MainPlayers == null || model.MainPlayers.Count == 0)
        {
            model.MainPlayers = Enumerable.Range(0, 5).Select(_ => new PlayerRegistrationViewModel()).ToList();
        }
        
        if (model.SubstitutePlayers == null)
        {
            model.SubstitutePlayers = new List<PlayerRegistrationViewModel>();
        }

        return View(model);
    }

    public IActionResult RegistrationSuccess(string teamName)
    {
        ViewBag.TeamName = teamName;
        return View();
    }

    public async Task<IActionResult> Details(int id)
    {
        var team = await _context.Teams
            .Include(t => t.Players)
            .Include(t => t.HomeMatches)
                .ThenInclude(m => m.Team2)
            .Include(t => t.AwayMatches)
                .ThenInclude(m => m.Team1)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null)
        {
            return NotFound();
        }

        // Nur bestätigte Teams sind öffentlich sichtbar (außer für Admins)
        var isAdmin = User.Identity?.IsAuthenticated ?? false;
        if (!isAdmin && team.Status != RegistrationStatus.Approved)
        {
            return NotFound();
        }

        // ViewModel erstellen
        var viewModel = new TeamDetailsViewModel
        {
            Id = team.Id,
            TeamName = team.TeamName,
            Tag = team.Tag,
            Description = team.Description,
            LogoPath = team.LogoPath,
            CaptainName = team.CaptainName,
            CaptainDiscord = team.DiscordName,
            MainPlayers = team.Players
                .Where(p => !p.IsSubstitute)
                .Select(p => new PlayerDisplayViewModel
                {
                    DisplayName = p.DisplayName,
                    RiotId = p.RiotId,
                    Position = p.Position.ToString(),
                    IsSubstitute = false
                })
                .ToList(),
            Substitutes = team.Players
                .Where(p => p.IsSubstitute)
                .Select(p => new PlayerDisplayViewModel
                {
                    DisplayName = p.DisplayName,
                    RiotId = p.RiotId,
                    Position = p.Position.ToString(),
                    IsSubstitute = true
                })
                .ToList()
        };

        // Alle Matches des Teams
        var allMatches = team.HomeMatches
            .Select(m => new { Match = m, IsHome = true })
            .Concat(team.AwayMatches.Select(m => new { Match = m, IsHome = false }))
            .ToList();

        // Statistiken berechnen
        var completedMatches = allMatches.Where(m => m.Match.Status == MatchStatus.Completed).ToList();
        viewModel.TotalMatches = completedMatches.Count;
        
        foreach (var match in completedMatches)
        {
            var teamScore = match.IsHome ? match.Match.Team1Score : match.Match.Team2Score;
            var opponentScore = match.IsHome ? match.Match.Team2Score : match.Match.Team1Score;
            
            if (teamScore > opponentScore)
                viewModel.Wins++;
            else if (teamScore < opponentScore)
                viewModel.Losses++;
        }

        // Letzte 5 Matches
        viewModel.RecentMatches = allMatches
            .Where(m => m.Match.Status == MatchStatus.Completed)
            .OrderByDescending(m => m.Match.ScheduledTime)
            .Take(5)
            .Select(m => new MatchDisplayViewModel
            {
                Id = m.Match.Id,
                Round = m.Match.Round,
                ScheduledTime = m.Match.ScheduledTime,
                Team1Name = m.Match.Team1?.TeamName ?? "TBD",
                Team2Name = m.Match.Team2?.TeamName ?? "TBD",
                Team1Score = m.Match.Team1Score,
                Team2Score = m.Match.Team2Score,
                Status = m.Match.Status.ToString(),
                IsHomeTeam = m.IsHome
            })
            .ToList();

        // Nächstes Match
        var nextMatch = allMatches
            .Where(m => m.Match.Status == MatchStatus.Scheduled && m.Match.ScheduledTime > DateTime.Now)
            .OrderBy(m => m.Match.ScheduledTime)
            .FirstOrDefault();

        if (nextMatch != null)
        {
            viewModel.NextMatch = new MatchDisplayViewModel
            {
                Id = nextMatch.Match.Id,
                Round = nextMatch.Match.Round,
                ScheduledTime = nextMatch.Match.ScheduledTime,
                Team1Name = nextMatch.Match.Team1?.TeamName ?? "TBD",
                Team2Name = nextMatch.Match.Team2?.TeamName ?? "TBD",
                Status = nextMatch.Match.Status.ToString(),
                IsHomeTeam = nextMatch.IsHome
            };
        }

        return View(viewModel);
    }

    private async Task<string> SaveTeamLogoAsync(IFormFile file)
    {
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "teamlogos");
        // Erstelle Verzeichnis, falls nicht vorhanden
        if (!Directory.Exists(uploadsFolder))
        {
            Directory.CreateDirectory(uploadsFolder);
        }

        // Generiere sicheren, zufälligen Dateinamen
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid()}{extension}";
        var filePath = Path.Combine(uploadsFolder, fileName);

        // Speichere Datei
        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(fileStream);
        }

        // Gebe relativen Pfad zurück (nicht absoluten lokalen Pfad)
        return $"/uploads/teamlogos/{fileName}";
    }

    private void DeleteTeamLogo(string logoPath)
    {
        try
        {
            if (!string.IsNullOrEmpty(logoPath))
            {
                var filePath = Path.Combine(_environment.WebRootPath, logoPath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Fehler beim Löschen des Teamlogos: {LogoPath}", logoPath);
        }
    }
    
    /// <summary>
    /// Admin-Endpoint: Aktualisiert Riot-Daten für alle Spieler eines Teams
    /// </summary>
    [Authorize(Roles = "Administrator")]
    [HttpPost]
    public async Task<IActionResult> UpdateRiotData(int id)
    {
        var (success, failed) = await _riotUpdater.UpdateTeamPlayersRiotDataAsync(id);
        
        TempData["SuccessMessage"] = $"Riot-Daten aktualisiert: {success} erfolgreich, {failed} fehlgeschlagen";
        
        return RedirectToAction(nameof(Details), new { id });
    }
}
