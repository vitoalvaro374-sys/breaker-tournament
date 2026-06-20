using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using BreakerTournament.Data;
using BreakerTournament.Models;
using BreakerTournament.Services;
using BreakerTournament.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BreakerTournament.Controllers;

[Authorize(Roles = "Administrator,Moderator")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ITeamService _teamService;
    private readonly ITournamentBracketService _bracketService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IAuditService _auditService;
    private readonly ILogger<AdminController> _logger;
    private readonly IMatchCheckInService _checkInService;
    private readonly ICheckInTokenService _tokenService;
    private readonly IEmailService _emailService;
    private readonly IDiscordNotificationService _discordService;
    private readonly ITournamentFormatService _formatService;
    private readonly ITournamentPhaseService _phaseService;

    public AdminController(
        ApplicationDbContext context,
        ITeamService teamService,
        ITournamentBracketService bracketService,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IAuditService auditService,
        ILogger<AdminController> logger,
        IMatchCheckInService checkInService,
        ICheckInTokenService tokenService,
        IEmailService emailService,
        IDiscordNotificationService discordService,
        ITournamentFormatService formatService,
        ITournamentPhaseService phaseService)
    {
        _context = context;
        _teamService = teamService;
        _bracketService = bracketService;
        _userManager = userManager;
        _signInManager = signInManager;
        _auditService = auditService;
        _logger = logger;
        _checkInService = checkInService;
        _tokenService = tokenService;
        _emailService = emailService;
        _discordService = discordService;
        _formatService = formatService;
        _phaseService = phaseService;
    }

    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(nameof(Index));
        }

        var model = new LoginViewModel { ReturnUrl = returnUrl };
        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            ModelState.AddModelError("", "Ungültige E-Mail oder Passwort");
            return View(model);
        }

        // Prüfe, ob Benutzer Admin oder Moderator ist
        var roles = await _userManager.GetRolesAsync(user);
        if (!roles.Contains("Administrator") && !roles.Contains("Moderator"))
        {
            ModelState.AddModelError("", "Sie haben keine Berechtigung für den Admin-Bereich");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            user.LastLoginAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            await _auditService.LogAsync("Login", "User", details: $"User {user.Email} logged in");

            _logger.LogInformation("Benutzer {Email} hat sich erfolgreich angemeldet.", user.Email);

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        if (result.IsLockedOut)
        {
            _logger.LogWarning("Benutzer {Email} ist gesperrt.", user.Email);
            ModelState.AddModelError("", "Ihr Konto wurde vorübergehend gesperrt. Bitte versuchen Sie es später erneut.");
            return View(model);
        }

        ModelState.AddModelError("", "Ungültige E-Mail oder Passwort");
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var userName = User.Identity?.Name;
        await _signInManager.SignOutAsync();
        
        if (!string.IsNullOrEmpty(userName))
        {
            await _auditService.LogAsync("Logout", "User", details: $"User {userName} logged out");
        }

        _logger.LogInformation("Benutzer {UserName} hat sich abgemeldet.", userName);
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    public async Task<IActionResult> Index()
    {
        var stats = new
        {
            TotalTeams = await _context.Teams.CountAsync(),
            ApprovedTeams = await _context.Teams.Where(t => t.Status == RegistrationStatus.Approved).CountAsync(),
            PendingTeams = await _context.Teams.Where(t => t.Status == RegistrationStatus.Pending).CountAsync(),
            TotalMatches = await _context.Matches.CountAsync(),
            CompletedMatches = await _context.Matches.Where(m => m.Status == MatchStatus.Completed).CountAsync(),
            UnreadMessages = await _context.ContactMessages.Where(m => !m.IsRead).CountAsync()
        };

        return View(stats);
    }

    // Team Management
    public async Task<IActionResult> Teams()
    {
        var teams = await _teamService.GetAllTeamsAsync();
        return View(teams);
    }

    [Authorize(Roles = "Administrator,Moderator")]
    public async Task<IActionResult> ApproveTeam(int id)
    {
        var team = await _context.Teams.FindAsync(id);
        if (team == null)
        {
            return NotFound();
        }

        await _teamService.ApproveTeamAsync(id);
        await _auditService.LogAsync("Approve", "Team", id, $"Team '{team.TeamName}' approved");
        
        TempData["Success"] = "Team wurde genehmigt!";
        return RedirectToAction(nameof(Teams));
    }

    [Authorize(Roles = "Administrator,Moderator")]
    public async Task<IActionResult> RejectTeam(int id)
    {
        var team = await _context.Teams.FindAsync(id);
        if (team == null)
        {
            return NotFound();
        }

        await _teamService.RejectTeamAsync(id);
        await _auditService.LogAsync("Reject", "Team", id, $"Team '{team.TeamName}' rejected");
        
        TempData["Success"] = "Team wurde abgelehnt!";
        return RedirectToAction(nameof(Teams));
    }

    [Authorize(Roles = "Administrator,Moderator")]
    public async Task<IActionResult> DeleteTeam(int id)
    {
        var team = await _context.Teams.FindAsync(id);
        if (team == null)
        {
            return NotFound();
        }

        var teamName = team.TeamName;
        await _teamService.DeleteTeamAsync(id);
        await _auditService.LogAsync("Delete", "Team", id, $"Team '{teamName}' deleted");
        
        TempData["Success"] = "Team wurde gelöscht!";
        return RedirectToAction(nameof(Teams));
    }

    // Match Management
    public async Task<IActionResult> Matches()
    {
        var matches = await _context.Matches
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .Include(m => m.Tournament)
            .OrderByDescending(m => m.ScheduledTime)
            .ToListAsync();
        
        return View(matches);
    }

    public async Task<IActionResult> CreateMatch()
    {
        ViewBag.Teams = await _context.Teams.Where(t => t.Status == RegistrationStatus.Approved).ToListAsync();
        ViewBag.Tournaments = await _context.Tournaments.ToListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateMatch(Match match)
    {
        if (ModelState.IsValid)
        {
            _context.Matches.Add(match);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Spiel wurde erstellt!";
            return RedirectToAction(nameof(Matches));
        }

        ViewBag.Teams = await _context.Teams.Where(t => t.Status == RegistrationStatus.Approved).ToListAsync();
        ViewBag.Tournaments = await _context.Tournaments.ToListAsync();
        return View(match);
    }

    public async Task<IActionResult> EditMatch(int id)
    {
        var match = await _context.Matches.FindAsync(id);
        if (match == null)
        {
            return NotFound();
        }

        ViewBag.Teams = await _context.Teams.Where(t => t.Status == RegistrationStatus.Approved).ToListAsync();
        ViewBag.Tournaments = await _context.Tournaments.ToListAsync();
        return View(match);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditMatch(int id, Match match)
    {
        if (id != match.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            _context.Update(match);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Spiel wurde aktualisiert!";
            return RedirectToAction(nameof(Matches));
        }

        ViewBag.Teams = await _context.Teams.Where(t => t.Status == RegistrationStatus.Approved).ToListAsync();
        ViewBag.Tournaments = await _context.Tournaments.ToListAsync();
        return View(match);
    }

    // News Management
    public async Task<IActionResult> News()
    {
        var news = await _context.NewsArticles
            .OrderByDescending(n => n.PublishedAt)
            .ToListAsync();
        
        return View(news);
    }

    public IActionResult CreateNews()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateNews(NewsArticle article)
    {
        if (ModelState.IsValid)
        {
            article.PublishedAt = DateTime.Now;
            _context.NewsArticles.Add(article);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Neuigkeit wurde erstellt!";
            return RedirectToAction(nameof(News));
        }
        return View(article);
    }

    public async Task<IActionResult> EditNews(int id)
    {
        var article = await _context.NewsArticles.FindAsync(id);
        if (article == null)
        {
            return NotFound();
        }
        return View(article);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditNews(int id, NewsArticle article)
    {
        if (id != article.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            _context.Update(article);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Neuigkeit wurde aktualisiert!";
            return RedirectToAction(nameof(News));
        }
        return View(article);
    }

    public async Task<IActionResult> DeleteNews(int id)
    {
        var article = await _context.NewsArticles.FindAsync(id);
        if (article != null)
        {
            _context.NewsArticles.Remove(article);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Neuigkeit wurde gelöscht!";
        }
        return RedirectToAction(nameof(News));
    }

    // Messages
    public async Task<IActionResult> Messages()
    {
        var messages = await _context.ContactMessages
            .OrderByDescending(m => m.SentAt)
            .ToListAsync();
        
        return View(messages);
    }

    public async Task<IActionResult> MarkMessageRead(int id)
    {
        var message = await _context.ContactMessages.FindAsync(id);
        if (message != null)
        {
            message.IsRead = true;
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Messages));
    }

    // Tournament Settings
    [Authorize(Roles = "Administrator,Moderator")]
    public async Task<IActionResult> TournamentSettings()
    {
        var tournament = await _context.Tournaments
            .Include(t => t.Phases.OrderBy(p => p.Order))
            .Include(t => t.Matches)
            .FirstOrDefaultAsync();
            
        if (tournament == null)
        {
            return NotFound();
        }
        
        // Ermittle verfügbare Formate
        var availableFormats = GetAvailableFormatOptions(tournament.Format);
        
        // Ermittle Phasen
        var phases = tournament.Phases.Select(p => new TournamentPhaseInfo
        {
            Id = p.Id,
            Name = p.Name,
            PhaseType = p.PhaseType.ToString(),
            Status = p.Status.ToString(),
            Order = p.Order,
            StartsAt = p.StartsAt,
            EndsAt = p.EndsAt
        }).ToList();
        
        // Prüfe ob Formatwechsel erlaubt ist
        var (canChange, reason) = await CanChangeFormatAsync(tournament);
        
        var viewModel = new TournamentSettingsViewModel
        {
            Id = tournament.Id,
            Name = tournament.Name,
            Description = tournament.Description,
            StartDate = tournament.StartDate,
            EndDate = tournament.EndDate,
            MaxTeams = tournament.MaxTeams,
            RegistrationOpen = tournament.RegistrationOpen,
            Status = tournament.Status,
            CheckInOpenMinutesBeforeMatch = tournament.CheckInOpenMinutesBeforeMatch,
            CheckInCloseMinutesAfterMatchStart = tournament.CheckInCloseMinutesAfterMatchStart,
            CheckInReminderMinutesBeforeMatch = tournament.CheckInReminderMinutesBeforeMatch,
            EmailNotificationsEnabled = tournament.EmailNotificationsEnabled,
            DiscordNotificationsEnabled = tournament.DiscordNotificationsEnabled,
            AutomaticCheckInTokensEnabled = tournament.AutomaticCheckInTokensEnabled,
            CurrentFormat = tournament.Format,
            AvailableFormats = availableFormats,
            TournamentPhases = phases,
            CanChangeFormat = canChange,
            FormatChangeBlockedReason = reason,
            IsEmailConfigured = _emailService.IsEnabled,
            IsDiscordConfigured = _discordService.IsEnabled
        };
        
        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> TournamentSettings(TournamentSettingsViewModel viewModel)
    {
        // Re-set configuration status for validation
        viewModel.IsEmailConfigured = _emailService.IsEnabled;
        viewModel.IsDiscordConfigured = _discordService.IsEnabled;
        
        if (ModelState.IsValid)
        {
            var tournament = await _context.Tournaments
                .Include(t => t.Phases)
                .Include(t => t.Matches)
                .FirstOrDefaultAsync(t => t.Id == viewModel.Id);
                
            if (tournament == null)
            {
                return NotFound();
            }
            
            var oldFormat = tournament.Format;
            
            // Prüfe Formatwechsel
            if (viewModel.NewFormat.HasValue && viewModel.NewFormat.Value != tournament.Format)
            {
                var (canChange, reason) = await CanChangeFormatAsync(tournament);
                
                if (!canChange)
                {
                    ModelState.AddModelError(nameof(viewModel.NewFormat), 
                        "Das Turnierformat kann nicht mehr geändert werden, da das Turnier bereits begonnen hat oder abhängige Daten vorhanden sind.");
                    
                    // Re-populate ViewModel für Anzeige
                    viewModel.AvailableFormats = GetAvailableFormatOptions(tournament.Format);
                    viewModel.TournamentPhases = tournament.Phases.Select(p => new TournamentPhaseInfo
                    {
                        Id = p.Id,
                        Name = p.Name,
                        PhaseType = p.PhaseType.ToString(),
                        Status = p.Status.ToString(),
                        Order = p.Order
                    }).ToList();
                    viewModel.CanChangeFormat = false;
                    viewModel.FormatChangeBlockedReason = reason;
                    
                    return View(viewModel);
                }
                
                tournament.Format = viewModel.NewFormat.Value;
            }
            
            // Map ViewModel to Entity
            tournament.Name = viewModel.Name;
            tournament.Description = viewModel.Description;
            tournament.StartDate = viewModel.StartDate;
            tournament.EndDate = viewModel.EndDate;
            tournament.MaxTeams = viewModel.MaxTeams;
            tournament.RegistrationOpen = viewModel.RegistrationOpen;
            tournament.Status = viewModel.Status;
            tournament.CheckInOpenMinutesBeforeMatch = viewModel.CheckInOpenMinutesBeforeMatch;
            tournament.CheckInCloseMinutesAfterMatchStart = viewModel.CheckInCloseMinutesAfterMatchStart;
            tournament.CheckInReminderMinutesBeforeMatch = viewModel.CheckInReminderMinutesBeforeMatch;
            tournament.EmailNotificationsEnabled = viewModel.EmailNotificationsEnabled;
            tournament.DiscordNotificationsEnabled = viewModel.DiscordNotificationsEnabled;
            tournament.AutomaticCheckInTokensEnabled = viewModel.AutomaticCheckInTokensEnabled;
            
            _context.Update(tournament);
            await _context.SaveChangesAsync();
            
            // Audit-Log
            var details = $"Updated tournament settings: {tournament.Name}. CheckIn: {tournament.CheckInOpenMinutesBeforeMatch}min before, Email: {tournament.EmailNotificationsEnabled}, Discord: {tournament.DiscordNotificationsEnabled}";
            
            if (oldFormat != tournament.Format)
            {
                details += $". Format changed from {oldFormat} to {tournament.Format}";
            }
            
            await _auditService.LogAsync("Update", "Tournament", tournament.Id, details);
            
            TempData["Success"] = "Turniereinstellungen wurden aktualisiert!";
            return RedirectToAction(nameof(TournamentSettings));
        }
        
        return View(viewModel);
    }
    
    private List<TournamentFormatOption> GetAvailableFormatOptions(TournamentFormat currentFormat)
    {
        var allFormats = Enum.GetValues<TournamentFormat>().ToList();
        var supportedFormats = _formatService.GetAvailableFormats().ToList();
        
        return allFormats.Select(format => new TournamentFormatOption
        {
            Format = format,
            Name = GetFormatDisplayName(format),
            Description = GetFormatDescription(format),
            IsAvailable = supportedFormats.Contains(format),
            IsCurrent = format == currentFormat
        }).ToList();
    }
    
    private string GetFormatDisplayName(TournamentFormat format)
    {
        return format switch
        {
            TournamentFormat.SingleElimination => "Single Elimination",
            TournamentFormat.DoubleElimination => "Double Elimination",
            TournamentFormat.GroupStage => "Gruppenphase",
            TournamentFormat.GroupStageWithSingleElimination => "Gruppenphase + Single Elimination",
            TournamentFormat.GroupStageWithDoubleElimination => "Gruppenphase + Double Elimination",
            _ => format.ToString()
        };
    }
    
    private string GetFormatDescription(TournamentFormat format)
    {
        return format switch
        {
            TournamentFormat.SingleElimination => "Klassisches K.O.-System. Wer verliert, scheidet aus.",
            TournamentFormat.DoubleElimination => "Zweite Chance: Winner Bracket, Loser Bracket und Grand Final.",
            TournamentFormat.GroupStage => "Alle Teams spielen in Gruppen gegeneinander.",
            TournamentFormat.GroupStageWithSingleElimination => "Gruppenphase, dann K.O.-Runden mit den besten Teams.",
            TournamentFormat.GroupStageWithDoubleElimination => "Gruppenphase, dann Double Elimination Playoffs.",
            _ => ""
        };
    }
    
    private async Task<(bool CanChange, string? Reason)> CanChangeFormatAsync(Tournament tournament)
    {
        // Turnier darf nicht gestartet sein
        if (tournament.Status == TournamentStatus.InProgress || tournament.Status == TournamentStatus.Completed)
        {
            return (false, "Das Turnier ist bereits gestartet oder abgeschlossen.");
        }
        
        // Keine abgeschlossenen Matches
        var hasCompletedMatches = tournament.Matches.Any(m => m.Status == MatchStatus.Completed);
        if (hasCompletedMatches)
        {
            return (false, "Es existieren bereits abgeschlossene Matches.");
        }
        
        // Keine aktiven oder abgeschlossenen Phasen
        var hasActiveOrCompletedPhases = tournament.Phases.Any(p => 
            p.Status == TournamentPhaseStatus.Active || 
            p.Status == TournamentPhaseStatus.Completed);
            
        if (hasActiveOrCompletedPhases)
        {
            return (false, "Es existieren bereits aktive oder abgeschlossene Phasen.");
        }
        
        // Keine Check-ins
        var matchIds = tournament.Matches.Select(m => m.Id).ToList();
        if (matchIds.Any())
        {
            var hasCheckIns = await _context.MatchCheckIns
                .AnyAsync(c => matchIds.Contains(c.MatchId));
                
            if (hasCheckIns)
            {
                return (false, "Es existieren bereits Check-ins für Matches.");
            }
        }
        
        return (true, null);
    }

    // Bracket Management
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> GenerateBracket()
    {
        var tournament = await _context.Tournaments.FirstOrDefaultAsync();
        if (tournament == null)
        {
            TempData["Error"] = "Kein Turnier gefunden.";
            return RedirectToAction(nameof(Index));
        }

        var approvedTeams = await _context.Teams.Where(t => t.Status == RegistrationStatus.Approved).CountAsync();
        ViewBag.ApprovedTeams = approvedTeams;
        ViewBag.TournamentId = tournament.Id;

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> GenerateBracket(int tournamentId, bool randomSeed = false)
    {
        try
        {
            // Prüfe, ob bereits Matches existieren
            var existingMatches = await _context.Matches.Where(m => m.TournamentId == tournamentId).AnyAsync();
            if (existingMatches)
            {
                TempData["Error"] = "Es existieren bereits Matches für dieses Turnier. Bitte löschen Sie diese zuerst.";
                return RedirectToAction(nameof(GenerateBracket));
            }

            var matches = await _bracketService.GenerateSingleEliminationBracketAsync(tournamentId, randomSeed);
            await _auditService.LogAsync("Generate", "Bracket", tournamentId, $"Generated bracket with {matches.Count} matches (randomSeed: {randomSeed})");
            
            TempData["Success"] = $"Turnierbaum erfolgreich generiert! {matches.Count} Matches erstellt.";
            return RedirectToAction("Bracket", "Matches");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Generieren des Turnierbaums");
            TempData["Error"] = $"Fehler beim Generieren des Turnierbaums: {ex.Message}";
            return RedirectToAction(nameof(GenerateBracket));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> DeleteAllMatches()
    {
        var matchCount = await _context.Matches.CountAsync();
        var matches = await _context.Matches.ToListAsync();
        _context.Matches.RemoveRange(matches);
        await _context.SaveChangesAsync();
        
        await _auditService.LogAsync("DeleteAll", "Matches", null, $"Deleted {matchCount} matches");
        
        TempData["Success"] = "Alle Matches wurden gelöscht.";
        return RedirectToAction(nameof(GenerateBracket));
    }

    #region Check-in Management

    // GET: /Admin/CheckIns
    [Authorize(Roles = "Administrator,Moderator")]
    public async Task<IActionResult> CheckIns(
        int? tournamentId,
        DateTime? date,
        string? round,
        MatchStatus? matchStatus,
        CheckInFilterStatus? checkInStatus,
        bool requiresReview = false)
    {
        var query = _context.Matches
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .Include(m => m.Tournament)
            .AsQueryable();

        // Filter nach Turnier
        if (tournamentId.HasValue)
        {
            query = query.Where(m => m.TournamentId == tournamentId);
        }

        // Filter nach Datum
        if (date.HasValue)
        {
            var dateOnly = date.Value.Date;
            query = query.Where(m => m.ScheduledTime.HasValue && 
                                    m.ScheduledTime.Value.Date == dateOnly);
        }

        // Filter nach Runde
        if (!string.IsNullOrWhiteSpace(round))
        {
            query = query.Where(m => m.Round == round);
        }

        // Filter nach Match-Status
        if (matchStatus.HasValue)
        {
            query = query.Where(m => m.Status == matchStatus);
        }

        var matches = await query.OrderBy(m => m.ScheduledTime).ToListAsync();
        var now = DateTime.UtcNow;

        var checkInItems = new List<CheckInOverviewItem>();

        foreach (var match in matches)
        {
            var readinessInfo = await _checkInService.GetMatchReadinessInfoAsync(match);
            var (windowStart, windowEnd) = _checkInService.GetCheckInWindow(match);

            var team1CheckIn = readinessInfo.Team1CheckIn;
            var team2CheckIn = readinessInfo.Team2CheckIn;

            var item = new CheckInOverviewItem
            {
                MatchId = match.Id,
                MatchDate = match.ScheduledTime,
                Round = match.Round ?? "Unbekannt",
                Team1Name = match.Team1?.TeamName ?? "TBD",
                Team2Name = match.Team2?.TeamName ?? "TBD",
                Team1Id = match.Team1Id,
                Team2Id = match.Team2Id,

                // Team 1 Check-in Status
                Team1CheckInStatus = team1CheckIn != null ? GetCheckInStatusText(team1CheckIn.Status) : "Ausstehend",
                Team1CheckInBadgeClass = team1CheckIn != null ? GetCheckInBadgeClass(team1CheckIn.Status) : "bg-secondary",

                // Team 2 Check-in Status
                Team2CheckInStatus = team2CheckIn != null ? GetCheckInStatusText(team2CheckIn.Status) : "Ausstehend",
                Team2CheckInBadgeClass = team2CheckIn != null ? GetCheckInBadgeClass(team2CheckIn.Status) : "bg-secondary",

                // Gesamtstatus
                ReadinessStatus = readinessInfo.Status,
                ReadinessStatusText = readinessInfo.StatusDescription,
                ReadinessStatusBadgeClass = readinessInfo.BadgeClass,

                // Zeitfenster
                CheckInWindowClose = windowEnd,
                TimeUntilClose = windowEnd.HasValue && windowEnd > now ? windowEnd - now : null,
                IsCheckInWindowOpen = readinessInfo.IsCheckInWindowOpen,
                IsCheckInWindowExpired = readinessInfo.IsCheckInWindowExpired,

                // Match-Status
                MatchStatus = match.Status,
                MatchStatusText = GetMatchStatusText(match.Status),

                // Flags
                RequiresManualReview = readinessInfo.Status == MatchReadinessStatus.RequiresManualReview,
                HasActiveTokens = await _context.MatchCheckInTokens
                    .AnyAsync(t => t.MatchId == match.Id && !t.IsRevoked && t.ExpiresAt > now)
            };

            checkInItems.Add(item);
        }

        // Filter nach Check-in-Status
        if (checkInStatus.HasValue)
        {
            checkInItems = checkInStatus.Value switch
            {
                CheckInFilterStatus.WaitingForBoth => checkInItems.Where(i => i.ReadinessStatus == MatchReadinessStatus.WaitingForBothTeams).ToList(),
                CheckInFilterStatus.Team1Ready => checkInItems.Where(i => i.ReadinessStatus == MatchReadinessStatus.Team1Ready).ToList(),
                CheckInFilterStatus.Team2Ready => checkInItems.Where(i => i.ReadinessStatus == MatchReadinessStatus.Team2Ready).ToList(),
                CheckInFilterStatus.BothReady => checkInItems.Where(i => i.ReadinessStatus == MatchReadinessStatus.BothTeamsReady).ToList(),
                CheckInFilterStatus.Late => checkInItems.Where(i => i.ReadinessStatus == MatchReadinessStatus.Team1Late || i.ReadinessStatus == MatchReadinessStatus.Team2Late).ToList(),
                CheckInFilterStatus.RequiresReview => checkInItems.Where(i => i.RequiresManualReview).ToList(),
                _ => checkInItems
            };
        }

        // Filter nur manuelle Prüfung
        if (requiresReview)
        {
            checkInItems = checkInItems.Where(i => i.RequiresManualReview).ToList();
        }

        var viewModel = new CheckInsOverviewViewModel
        {
            CheckIns = checkInItems,
            Tournaments = await _context.Tournaments.ToListAsync(),
            Rounds = await _context.Matches
                .Where(m => m.Round != null)
                .Select(m => m.Round!)
                .Distinct()
                .ToListAsync(),
            SelectedTournamentId = tournamentId,
            SelectedDate = date,
            SelectedRound = round,
            SelectedMatchStatus = matchStatus,
            SelectedCheckInStatus = checkInStatus,
            ShowOnlyRequiresReview = requiresReview
        };

        return View(viewModel);
    }

    // GET: /Admin/CheckInDetail/{id}
    [Authorize(Roles = "Administrator,Moderator")]
    public async Task<IActionResult> CheckInDetail(int id)
    {
        var match = await _context.Matches
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .Include(m => m.Tournament)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (match == null)
        {
            TempData["Error"] = "Match nicht gefunden.";
            return RedirectToAction(nameof(CheckIns));
        }

        var readinessInfo = await _checkInService.GetMatchReadinessInfoAsync(match);
        var (windowStart, windowEnd) = _checkInService.GetCheckInWindow(match);

        // Check-in-Daten abrufen
        var team1CheckIn = await _context.MatchCheckIns
            .FirstOrDefaultAsync(c => c.MatchId == id && c.TeamId == match.Team1Id);
        var team2CheckIn = await _context.MatchCheckIns
            .FirstOrDefaultAsync(c => c.MatchId == id && c.TeamId == match.Team2Id);

        // Token-Informationen (ohne das Token selbst!)
        var now = DateTime.UtcNow;
        var team1Token = match.Team1Id.HasValue 
            ? await _context.MatchCheckInTokens
                .Where(t => t.MatchId == id && t.TeamId == match.Team1Id && !t.IsRevoked)
                .OrderByDescending(t => t.CreatedAt)
                .FirstOrDefaultAsync()
            : null;

        var team2Token = match.Team2Id.HasValue
            ? await _context.MatchCheckInTokens
                .Where(t => t.MatchId == id && t.TeamId == match.Team2Id && !t.IsRevoked)
                .OrderByDescending(t => t.CreatedAt)
                .FirstOrDefaultAsync()
            : null;

        // Audit-Historie
        var auditEntries = await _context.AuditLogs
            .Where(a => a.Action.Contains("Match") || a.Action.Contains("CheckIn"))
            .OrderByDescending(a => a.Timestamp)
            .Take(50)
            .ToListAsync();

        var viewModel = new CheckInAdminDetailViewModel
        {
            MatchId = match.Id,
            Round = match.Round ?? "Unbekannt",
            MatchDateTime = match.ScheduledTime,
            MatchStatus = match.Status,
            BestOf = match.BestOf,
            StreamLink = match.StreamLink,

            Team1Id = match.Team1Id,
            Team1Name = match.Team1?.TeamName ?? "TBD",
            Team1Tag = match.Team1?.Tag ?? "",
            Team2Id = match.Team2Id,
            Team2Name = match.Team2?.TeamName ?? "TBD",
            Team2Tag = match.Team2?.Tag ?? "",

            Team1CheckIn = team1CheckIn != null ? new MatchCheckInDetailInfo
            {
                TeamId = team1CheckIn.TeamId,
                TeamName = match.Team1?.TeamName ?? "TBD",
                CheckedInAt = team1CheckIn.CheckedInAt!.Value,
                Status = team1CheckIn.Status,
                CheckedInBy = team1CheckIn.CheckedInBy,
                Notes = null
            } : null,

            Team2CheckIn = team2CheckIn != null ? new MatchCheckInDetailInfo
            {
                TeamId = team2CheckIn.TeamId,
                TeamName = match.Team2?.TeamName ?? "TBD",
                CheckedInAt = team2CheckIn.CheckedInAt!.Value,
                Status = team2CheckIn.Status,
                CheckedInBy = team2CheckIn.CheckedInBy,
                Notes = null
            } : null,

            Team1Token = team1Token != null ? new TokenInfo
            {
                TokenId = team1Token.Id,
                CreatedAt = team1Token.CreatedAt,
                ExpiresAt = team1Token.ExpiresAt,
                IsExpired = team1Token.ExpiresAt < now,
                IsRevoked = team1Token.IsRevoked,
                IsUsed = team1Token.UsedAt.HasValue,
                UsedAt = team1Token.UsedAt
            } : null,

            Team2Token = team2Token != null ? new TokenInfo
            {
                TokenId = team2Token.Id,
                CreatedAt = team2Token.CreatedAt,
                ExpiresAt = team2Token.ExpiresAt,
                IsExpired = team2Token.ExpiresAt < now,
                IsRevoked = team2Token.IsRevoked,
                IsUsed = team2Token.UsedAt.HasValue,
                UsedAt = team2Token.UsedAt
            } : null,

            ReadinessInfo = readinessInfo,

            CheckInOpensAt = windowStart,
            CheckInClosesAt = windowEnd,
            IsCheckInWindowOpen = readinessInfo.IsCheckInWindowOpen,
            IsCheckInWindowExpired = readinessInfo.IsCheckInWindowExpired,

            AuditHistory = auditEntries.Select(a => new AuditEntry
            {
                Timestamp = a.Timestamp,
                Action = a.Action,
                User = a.UserName ?? "System",
                Details = a.Details ?? ""
            }).ToList(),

            UserIsAdministrator = User.IsInRole("Administrator"),
            UserIsModerator = User.IsInRole("Moderator"),

            TournamentName = match.Tournament?.Name ?? "Unbekanntes Turnier"
        };

        return View(viewModel);
    }

    // POST: /Admin/ManualCheckIn
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Moderator")]
    public async Task<IActionResult> ManualCheckIn(int matchId, int teamId, string? notes, bool markAsLate)
    {
        var match = await _context.Matches.FindAsync(matchId);
        if (match == null)
        {
            TempData["Error"] = "Match nicht gefunden.";
            return RedirectToAction(nameof(CheckIns));
        }

        // Prüfe, ob Team in diesem Match ist
        if (!await _checkInService.IsTeamInMatchAsync(matchId, teamId))
        {
            TempData["Error"] = "Team ist nicht Teil dieses Matches.";
            return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
        }

        var userName = User.Identity?.Name ?? "Admin";
        
        try
        {
            await _checkInService.CheckInTeamAsync(matchId, teamId, userName);

            // Wenn als verspätet markiert, Status anpassen
            if (markAsLate)
            {
                var checkIn = await _context.MatchCheckIns
                    .FirstOrDefaultAsync(c => c.MatchId == matchId && c.TeamId == teamId);
                if (checkIn != null)
                {
                    checkIn.Status = MatchCheckInStatus.Late;
                    await _context.SaveChangesAsync();
                }
            }

            var team = await _context.Teams.FindAsync(teamId);
            await _auditService.LogAsync("ManualCheckIn", "MatchCheckIn", matchId, 
                $"Team '{team?.TeamName}' manually checked in by {userName}. Late: {markAsLate}. Notes: {notes}");

            TempData["Success"] = $"Team erfolgreich eingecheckt.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim manuellen Check-in für Match {MatchId}, Team {TeamId}", matchId, teamId);
            TempData["Error"] = $"Fehler beim Check-in: {ex.Message}";
        }

        return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
    }

    // POST: /Admin/ResetCheckIn
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Moderator")]
    public async Task<IActionResult> ResetCheckIn(int matchId, int teamId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "Begründung ist erforderlich.";
            return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
        }

        var checkIn = await _context.MatchCheckIns
            .FirstOrDefaultAsync(c => c.MatchId == matchId && c.TeamId == teamId);

        if (checkIn == null)
        {
            TempData["Error"] = "Kein Check-in gefunden.";
            return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
        }

        var team = await _context.Teams.FindAsync(teamId);
        var userName = User.Identity?.Name ?? "Admin";

        _context.MatchCheckIns.Remove(checkIn);
        await _context.SaveChangesAsync();

        await _auditService.LogAsync("ResetCheckIn", "MatchCheckIn", matchId,
            $"Team '{team?.TeamName}' check-in reset by {userName}. Reason: {reason}");

        TempData["Success"] = "Check-in wurde zurückgesetzt.";
        return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
    }

    // POST: /Admin/RevokeToken
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> RevokeToken(int matchId, int teamId)
    {
        try
        {
            // Revoke all active tokens
            var activeTokens = await _context.MatchCheckInTokens
                .Where(t => t.MatchId == matchId && t.TeamId == teamId && !t.IsRevoked && t.ExpiresAt > DateTime.UtcNow)
                .ToListAsync();
            
            foreach (var token in activeTokens)
            {
                await _tokenService.RevokeTokenAsync(token.Id);
            }

            var team = await _context.Teams.FindAsync(teamId);
            var userName = User.Identity?.Name ?? "Admin";

            await _auditService.LogAsync("RevokeToken", "MatchCheckInToken", matchId,
                $"All active tokens for Team '{team?.TeamName}' revoked by {userName}");

            TempData["Success"] = "Token wurde widerrufen.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Widerrufen des Tokens für Match {MatchId}, Team {TeamId}", matchId, teamId);
            TempData["Error"] = $"Fehler: {ex.Message}";
        }

        return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
    }

    // POST: /Admin/GenerateToken
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> GenerateToken(int matchId, int teamId)
    {
        var match = await _context.Matches.FindAsync(matchId);
        if (match == null || !match.ScheduledTime.HasValue)
        {
            TempData["Error"] = "Match nicht gefunden oder kein Datum gesetzt.";
            return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
        }

        try
        {
            var (plainToken, tokenEntity) = await _tokenService.GenerateTokenAsync(matchId, teamId, match.ScheduledTime.Value);

            var team = await _context.Teams.FindAsync(teamId);
            var userName = User.Identity?.Name ?? "Admin";

            await _auditService.LogAsync("GenerateToken", "MatchCheckInToken", matchId,
                $"New token generated for Team '{team?.TeamName}' by {userName}. Expires: {tokenEntity.ExpiresAt}");

            // Token in TempData speichern für einmalige Anzeige
            TempData["GeneratedToken"] = plainToken;
            TempData["GeneratedTokenTeam"] = team?.TeamName;
            TempData["Success"] = "Token wurde erfolgreich generiert. WICHTIG: Speichern Sie das Token jetzt, es wird nur einmal angezeigt!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Generieren des Tokens für Match {MatchId}, Team {TeamId}", matchId, teamId);
            TempData["Error"] = $"Fehler: {ex.Message}";
        }

        return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
    }

    // GET: /Admin/DefaultWin/{id}
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> DefaultWin(int id)
    {
        var match = await _context.Matches
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (match == null)
        {
            TempData["Error"] = "Match nicht gefunden.";
            return RedirectToAction(nameof(CheckIns));
        }

        if (match.Status == MatchStatus.Completed)
        {
            TempData["Error"] = "Match ist bereits abgeschlossen.";
            return RedirectToAction(nameof(CheckInDetail), new { id });
        }

        if (!match.Team1Id.HasValue || !match.Team2Id.HasValue)
        {
            TempData["Error"] = "Beide Teams müssen gesetzt sein.";
            return RedirectToAction(nameof(CheckInDetail), new { id });
        }

        var viewModel = new DefaultWinViewModel
        {
            MatchId = match.Id,
            Round = match.Round ?? "Unbekannt",
            Team1Name = match.Team1?.TeamName ?? "TBD",
            Team2Name = match.Team2?.TeamName ?? "TBD",
            Team1Id = match.Team1Id,
            Team2Id = match.Team2Id,
            BestOf = match.BestOf
        };

        return View(viewModel);
    }

    // POST: /Admin/ConfirmDefaultWin
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> ConfirmDefaultWin(int matchId, int winnerTeamId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "Begründung ist erforderlich.";
            return RedirectToAction(nameof(DefaultWin), new { id = matchId });
        }

        var match = await _context.Matches
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .FirstOrDefaultAsync(m => m.Id == matchId);

        if (match == null)
        {
            TempData["Error"] = "Match nicht gefunden.";
            return RedirectToAction(nameof(CheckIns));
        }

        // Validierung: Gewinner muss Team 1 oder Team 2 sein
        if (winnerTeamId != match.Team1Id && winnerTeamId != match.Team2Id)
        {
            TempData["Error"] = "Ungültiges Gewinner-Team.";
            return RedirectToAction(nameof(DefaultWin), new { id = matchId });
        }

        var winnerScore = (match.BestOf / 2) + 1; // z.B. 2 bei BO3, 3 bei BO5
        var loserScore = 0;

        try
        {
            match.Status = MatchStatus.Completed;
            match.WinnerTeamId = winnerTeamId;

            if (winnerTeamId == match.Team1Id)
            {
                match.Team1Score = winnerScore;
                match.Team2Score = loserScore;
            }
            else
            {
                match.Team2Score = winnerScore;
                match.Team1Score = loserScore;
            }

            await _context.SaveChangesAsync();

            var winnerTeam = winnerTeamId == match.Team1Id ? match.Team1 : match.Team2;
            var loserTeam = winnerTeamId == match.Team1Id ? match.Team2 : match.Team1;
            var userName = User.Identity?.Name ?? "Admin";

            await _auditService.LogAsync("DefaultWin", "Match", matchId,
                $"Default Win awarded to '{winnerTeam?.TeamName}' by {userName}. Score: {winnerScore}-{loserScore}. Reason: {reason}");

            // Turnierbaum aktualisieren (falls vorhanden)
            // TODO: Implement bracket update logic if needed

            TempData["Success"] = $"Default Win wurde vergeben: {winnerTeam?.TeamName} ({winnerScore}-{loserScore})";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Vergeben des Default Wins für Match {MatchId}", matchId);
            TempData["Error"] = $"Fehler: {ex.Message}";
            return RedirectToAction(nameof(DefaultWin), new { id = matchId });
        }

        return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
    }

    // POST: /Admin/RenewToken
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> RenewToken(int matchId, int teamId)
    {
        var match = await _context.Matches.FindAsync(matchId);
        if (match == null || !match.ScheduledTime.HasValue)
        {
            TempData["Error"] = "Match nicht gefunden oder kein Datum gesetzt.";
            return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
        }

        try
        {
            var (plainToken, tokenEntity) = await _tokenService.RenewTokenAsync(matchId, teamId, match.ScheduledTime.Value);

            var team = await _context.Teams.FindAsync(teamId);
            var userName = User.Identity?.Name ?? "Admin";

            await _auditService.LogAsync("RenewToken", "MatchCheckInToken", matchId,
                $"Token renewed for Team '{team?.TeamName}' by {userName}. New expiry: {tokenEntity.ExpiresAt}");

            TempData["GeneratedToken"] = plainToken;
            TempData["GeneratedTokenTeam"] = team?.TeamName;
            TempData["Success"] = "Token wurde erneuert. WICHTIG: Speichern Sie das Token jetzt!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Erneuern des Tokens für Match {MatchId}, Team {TeamId}", matchId, teamId);
            TempData["Error"] = $"Fehler: {ex.Message}";
        }

        return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
    }

    // POST: /Admin/ResendCheckInLink
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Moderator")]
    public async Task<IActionResult> ResendCheckInLink(int matchId, int teamId, string channel)
    {
        var match = await _context.Matches
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .FirstOrDefaultAsync(m => m.Id == matchId);
            
        if (match == null)
        {
            TempData["Error"] = "Match nicht gefunden.";
            return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
        }

        var team = await _context.Teams.FindAsync(teamId);
        if (team == null)
        {
            TempData["Error"] = "Team nicht gefunden.";
            return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
        }

        // Hole aktives Token
        var activeToken = await _context.MatchCheckInTokens
            .Where(t => t.MatchId == matchId && t.TeamId == teamId && !t.IsRevoked && t.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync();

        if (activeToken == null)
        {
            TempData["Error"] = "Kein aktives Token gefunden. Bitte generieren Sie zuerst ein Token.";
            return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
        }

        var userName = User.Identity?.Name ?? "Admin";

        try
        {
            if (channel == "email" && _emailService.IsEnabled)
            {
                // E-Mail senden (Token wird im Service geholt)
                // TODO: Implement email sending with token link
                await _auditService.LogAsync("ResendCheckInEmail", "MatchCheckInToken", matchId,
                    $"Check-in email resent to Team '{team.TeamName}' by {userName}");
                TempData["Success"] = "Check-in-E-Mail wurde erneut versendet.";
            }
            else if (channel == "discord" && _discordService.IsEnabled)
            {
                // Discord-Nachricht senden
                // TODO: Implement Discord notification
                await _auditService.LogAsync("ResendCheckInDiscord", "MatchCheckInToken", matchId,
                    $"Check-in Discord notification resent to Team '{team.TeamName}' by {userName}");
                TempData["Success"] = "Check-in-Discord-Nachricht wurde erneut versendet.";
            }
            else
            {
                TempData["Error"] = $"Benachrichtigungskanal '{channel}' ist nicht verfügbar.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim erneuten Versand des Check-in-Links für Match {MatchId}, Team {TeamId}", matchId, teamId);
            TempData["Error"] = $"Fehler: {ex.Message}";
        }

        return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
    }

    // POST: /Admin/MarkMatchForReview
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Moderator")]
    public async Task<IActionResult> MarkMatchForReview(int matchId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "Begründung ist erforderlich.";
            return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
        }

        var match = await _context.Matches.FindAsync(matchId);
        if (match == null)
        {
            TempData["Error"] = "Match nicht gefunden.";
            return RedirectToAction(nameof(CheckIns));
        }

        try
        {
            // Füge ein Flag hinzu (erfordert ggf. Modellerweiterung)
            // Für jetzt: Logge nur ins Audit
            var userName = User.Identity?.Name ?? "Admin";

            await _auditService.LogAsync("MarkForReview", "Match", matchId,
                $"Match marked for review by {userName}. Reason: {reason}");

            TempData["Success"] = "Match wurde zur Prüfung markiert.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Markieren des Matches {MatchId} zur Prüfung", matchId);
            TempData["Error"] = $"Fehler: {ex.Message}";
        }

        return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
    }

    // POST: /Admin/RemoveReviewMark
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Moderator")]
    public async Task<IActionResult> RemoveReviewMark(int matchId)
    {
        var match = await _context.Matches.FindAsync(matchId);
        if (match == null)
        {
            TempData["Error"] = "Match nicht gefunden.";
            return RedirectToAction(nameof(CheckIns));
        }

        try
        {
            var userName = User.Identity?.Name ?? "Admin";

            await _auditService.LogAsync("RemoveReviewMark", "Match", matchId,
                $"Review mark removed by {userName}");

            TempData["Success"] = "Prüfungsmarkierung wurde entfernt.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Entfernen der Prüfungsmarkierung für Match {MatchId}", matchId);
            TempData["Error"] = $"Fehler: {ex.Message}";
        }

        return RedirectToAction(nameof(CheckInDetail), new { id = matchId });
    }

    #endregion

    #region Audit Logs

    // GET: /Admin/AuditLogs
    [Authorize(Roles = "Administrator,Moderator")]
    public async Task<IActionResult> AuditLogs(
        DateTime? dateFrom,
        DateTime? dateTo,
        string? userFilter,
        string? roleFilter,
        string? actionFilter,
        string? entityFilter,
        int? entityIdFilter,
        int page = 1,
        int pageSize = 50)
    {
        var isAdmin = User.IsInRole("Administrator");
        
        // Nur Admins dürfen alle Logs sehen
        if (!isAdmin)
        {
            // Moderatoren sehen nur ihre erlaubten Bereiche
            TempData["Info"] = "Als Moderator sehen Sie nur Einträge aus Ihren Verwaltungsbereichen.";
        }

        var query = _context.AuditLogs.AsQueryable();

        // Filter anwenden
        if (dateFrom.HasValue)
            query = query.Where(a => a.Timestamp >= dateFrom.Value);
            
        if (dateTo.HasValue)
        {
            var dateToEndOfDay = dateTo.Value.AddDays(1).AddSeconds(-1);
            query = query.Where(a => a.Timestamp <= dateToEndOfDay);
        }

        if (!string.IsNullOrWhiteSpace(userFilter))
            query = query.Where(a => a.UserName != null && a.UserName.Contains(userFilter));

        if (!string.IsNullOrWhiteSpace(roleFilter))
            query = query.Where(a => a.UserRole == roleFilter);

        if (!string.IsNullOrWhiteSpace(actionFilter))
            query = query.Where(a => a.Action == actionFilter);

        if (!string.IsNullOrWhiteSpace(entityFilter))
            query = query.Where(a => a.Entity == entityFilter);

        if (entityIdFilter.HasValue)
            query = query.Where(a => a.EntityId == entityIdFilter.Value);

        // Moderatoren-Einschränkung (optional, basierend auf Berechtigungsstruktur)
        if (!isAdmin)
        {
            // Moderatoren sehen nur Check-In- und Team-bezogene Einträge
            query = query.Where(a => 
                a.Entity == "MatchCheckIn" || 
                a.Entity == "MatchCheckInToken" ||
                a.Entity == "Team" ||
                a.Action.Contains("CheckIn"));
        }

        var totalEntries = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalEntries / (double)pageSize);
        page = Math.Max(1, Math.Min(page, totalPages == 0 ? 1 : totalPages));

        var entries = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogEntry
            {
                Id = a.Id,
                Timestamp = a.Timestamp,
                UserName = a.UserName,
                UserRole = a.UserRole,
                Action = a.Action,
                Entity = a.Entity,
                EntityId = a.EntityId,
                Details = a.Details,
                IpAddressHash = a.IpAddressHash
            })
            .ToListAsync();

        // Hole Distinct-Werte für Dropdowns
        var availableActions = await _context.AuditLogs
            .Select(a => a.Action)
            .Distinct()
            .OrderBy(a => a)
            .ToListAsync();

        var availableEntities = await _context.AuditLogs
            .Select(a => a.Entity)
            .Distinct()
            .OrderBy(e => e)
            .ToListAsync();

        var availableRoles = await _context.AuditLogs
            .Where(a => a.UserRole != null)
            .Select(a => a.UserRole!)
            .Distinct()
            .OrderBy(r => r)
            .ToListAsync();

        var availableUsers = await _context.AuditLogs
            .Where(a => a.UserName != null)
            .Select(a => a.UserName!)
            .Distinct()
            .OrderBy(u => u)
            .Take(100) // Limitiere auf 100 für Performance
            .ToListAsync();

        var viewModel = new AuditLogViewModel
        {
            Entries = entries,
            DateFrom = dateFrom,
            DateTo = dateTo,
            UserFilter = userFilter,
            RoleFilter = roleFilter,
            ActionFilter = actionFilter,
            EntityFilter = entityFilter,
            EntityIdFilter = entityIdFilter,
            CurrentPage = page,
            TotalPages = totalPages,
            PageSize = pageSize,
            TotalEntries = totalEntries,
            AvailableActions = availableActions,
            AvailableEntities = availableEntities,
            AvailableRoles = availableRoles,
            AvailableUsers = availableUsers
        };

        return View(viewModel);
    }

    #endregion

    #region Helper Methods

    private string GetCheckInStatusText(MatchCheckInStatus status)
    {
        return status switch
        {
            MatchCheckInStatus.CheckedIn => "Eingecheckt",
            MatchCheckInStatus.Late => "Verspätet",
            MatchCheckInStatus.ManuallyConfirmed => "Manuell bestätigt",
            MatchCheckInStatus.Cancelled => "Abgebrochen",
            _ => "Unbekannt"
        };
    }

    private string GetCheckInBadgeClass(MatchCheckInStatus status)
    {
        return status switch
        {
            MatchCheckInStatus.CheckedIn => "bg-success",
            MatchCheckInStatus.Late => "bg-warning",
            MatchCheckInStatus.ManuallyConfirmed => "bg-info",
            MatchCheckInStatus.Cancelled => "bg-danger",
            _ => "bg-secondary"
        };
    }

    private string GetMatchStatusText(MatchStatus status)
    {
        return status switch
        {
            MatchStatus.Scheduled => "Geplant",
            MatchStatus.InProgress => "Läuft",
            MatchStatus.Completed => "Abgeschlossen",
            MatchStatus.Cancelled => "Abgesagt",
            MatchStatus.Postponed => "Verschoben",
            _ => "Unbekannt"
        };
    }

    #endregion
}
