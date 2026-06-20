using BreakerTournament.Data;
using BreakerTournament.Services;
using BreakerTournament.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace BreakerTournament.Controllers;

/// <summary>
/// Controller für Token-basierte Team-Check-ins.
/// WICHTIG: Tokens werden niemals im Klartext geloggt oder gespeichert.
/// </summary>
public class CheckInController : Controller
{
    private readonly ICheckInTokenService _tokenService;
    private readonly IMatchCheckInService _checkInService;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CheckInController> _logger;

    public CheckInController(
        ICheckInTokenService tokenService,
        IMatchCheckInService checkInService,
        ApplicationDbContext context,
        ILogger<CheckInController> logger)
    {
        _tokenService = tokenService;
        _checkInService = checkInService;
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// GET /check-in/{token}
    /// Zeigt die Check-in-Seite für ein Team.
    /// </summary>
    [HttpGet("check-in/{token}")]
    public async Task<IActionResult> Index(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return RedirectToAction(nameof(Error), new { 
                errorType = CheckInErrorType.InvalidToken 
            });
        }

        // Validiere Token
        var (isValid, errorMessage, tokenEntity, match, team) = 
            await _tokenService.ValidateTokenAsync(token);

        if (!isValid || tokenEntity == null || match == null || team == null)
        {
            _logger.LogWarning("Check-in-Seite: Token-Validierung fehlgeschlagen.");
            
            // Bestimme Fehlertyp
            var errorType = CheckInErrorType.InvalidToken;
            if (errorMessage?.Contains("abgelaufen") == true)
                errorType = CheckInErrorType.ExpiredToken;
            else if (errorMessage?.Contains("verwendet") == true)
                errorType = CheckInErrorType.UsedToken;
            else if (errorMessage?.Contains("widerrufen") == true)
                errorType = CheckInErrorType.RevokedToken;

            return RedirectToAction(nameof(Error), new { errorType });
        }

        // Bestimme Gegner
        var opponent = match.Team1Id == team.Id ? match.Team2 : match.Team1;
        if (opponent == null)
        {
            _logger.LogError(
                "Check-in-Seite: Gegner für Match {MatchId} nicht gefunden.",
                match.Id);
            return RedirectToAction(nameof(Error), new { 
                errorType = CheckInErrorType.ServerError 
            });
        }

        // Hole Check-in-Zeitfenster
        var window = _checkInService.GetCheckInWindow(match);
        if (!window.StartTime.HasValue || !window.EndTime.HasValue)
        {
            _logger.LogError(
                "Check-in-Seite: Zeitfenster für Match {MatchId} konnte nicht berechnet werden.",
                match.Id);
            return RedirectToAction(nameof(Error), new { 
                errorType = CheckInErrorType.ServerError 
            });
        }

        // Prüfe aktuellen Check-in-Status
        var existingCheckIn = await _checkInService.GetCheckInAsync(match.Id, team.Id);
        
        var now = DateTime.UtcNow;
        var isCheckInOpen = now >= window.StartTime.Value && now <= window.EndTime.Value;

        var viewModel = new CheckInViewModel
        {
            TokenId = tokenEntity.Id,
            TeamName = team.TeamName,
            OpponentName = opponent.TeamName,
            TournamentName = match.Tournament?.Name ?? "Unbekanntes Turnier",
            Round = match.Round ?? "Unbekannt",
            MatchDateTime = match.ScheduledTime,
            CheckInOpensAt = window.StartTime.Value,
            CheckInClosesAt = window.EndTime.Value,
            CurrentCheckInStatus = existingCheckIn?.Status,
            IsCheckInOpen = isCheckInOpen,
            IsAlreadyCheckedIn = existingCheckIn != null && 
                (existingCheckIn.Status == Models.MatchCheckInStatus.CheckedIn ||
                 existingCheckIn.Status == Models.MatchCheckInStatus.Late ||
                 existingCheckIn.Status == Models.MatchCheckInStatus.ManuallyConfirmed)
        };

        // WICHTIG: Token wird nicht im ViewModel gespeichert
        // Es wird nur in der URL beim ersten Aufruf verwendet
        ViewData["PlainToken"] = token;

        return View(viewModel);
    }

    /// <summary>
    /// POST /check-in/{token}
    /// Führt den Check-in durch.
    /// </summary>
    [HttpPost("check-in/{token}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitCheckIn(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return RedirectToAction(nameof(Error), new { 
                errorType = CheckInErrorType.InvalidToken 
            });
        }

        // Validiere Token erneut
        var (isValid, errorMessage, tokenEntity, match, team) = 
            await _tokenService.ValidateTokenAsync(token);

        if (!isValid || tokenEntity == null || match == null || team == null)
        {
            _logger.LogWarning("Check-in-Submit: Token-Validierung fehlgeschlagen.");
            
            var errorType = CheckInErrorType.InvalidToken;
            if (errorMessage?.Contains("abgelaufen") == true)
                errorType = CheckInErrorType.ExpiredToken;
            else if (errorMessage?.Contains("verwendet") == true)
                errorType = CheckInErrorType.UsedToken;
            else if (errorMessage?.Contains("widerrufen") == true)
                errorType = CheckInErrorType.RevokedToken;

            return RedirectToAction(nameof(Error), new { errorType });
        }

        // Prüfe, ob bereits eingecheckt
        var existingCheckIn = await _checkInService.GetCheckInAsync(match.Id, team.Id);
        if (existingCheckIn != null && 
            (existingCheckIn.Status == Models.MatchCheckInStatus.CheckedIn ||
             existingCheckIn.Status == Models.MatchCheckInStatus.Late ||
             existingCheckIn.Status == Models.MatchCheckInStatus.ManuallyConfirmed))
        {
            return RedirectToAction(nameof(AlreadyCheckedIn));
        }

        // Führe Check-in durch (in Transaktion)
        try
        {
            // Verwende Transaktion für atomare Operation
            using var transaction = await _context.Database.BeginTransactionAsync();

            // Check-in durchführen
            var (success, checkInErrorMessage, status) = await _checkInService.CheckInTeamAsync(
                match.Id,
                team.Id,
                $"Token-Check-in (Team Captain)");

            if (!success)
            {
                await transaction.RollbackAsync();
                
                _logger.LogWarning(
                    "Check-in fehlgeschlagen für Match {MatchId}, Team {TeamId}: {Error}",
                    match.Id, team.Id, checkInErrorMessage);

                var errorType = CheckInErrorType.WindowClosed;
                if (checkInErrorMessage?.Contains("bereits") == true)
                    errorType = CheckInErrorType.AlreadyCheckedIn;

                return RedirectToAction(nameof(Error), new { 
                    errorType,
                    message = checkInErrorMessage 
                });
            }

            // Markiere Token als verwendet
            await _tokenService.MarkTokenAsUsedAsync(tokenEntity.Id);

            await transaction.CommitAsync();

            _logger.LogInformation(
                "Erfolgreicher Token-Check-in für Match {MatchId}, Team {TeamId}, Status: {Status}",
                match.Id, team.Id, status);

            return RedirectToAction(nameof(Success), new { 
                teamName = team.TeamName,
                status = status.ToString()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Fehler beim Check-in für Match {MatchId}, Team {TeamId}",
                match.Id, team.Id);
            
            return RedirectToAction(nameof(Error), new { 
                errorType = CheckInErrorType.ServerError 
            });
        }
    }

    /// <summary>
    /// Zeigt Erfolgsseite nach Check-in.
    /// </summary>
    [HttpGet("check-in/success")]
    public IActionResult Success(string teamName, string status)
    {
        ViewData["TeamName"] = teamName ?? "Ihr Team";
        ViewData["Status"] = status ?? "CheckedIn";
        return View();
    }

    /// <summary>
    /// Zeigt Fehlerseite.
    /// </summary>
    [HttpGet("check-in/error")]
    public IActionResult Error(CheckInErrorType errorType, string? message = null)
    {
        var viewModel = new CheckInErrorViewModel
        {
            ErrorType = errorType,
            ErrorMessage = message ?? GetDefaultErrorMessage(errorType),
            ErrorTitle = GetErrorTitle(errorType)
        };

        return View(viewModel);
    }

    /// <summary>
    /// Zeigt "Bereits eingecheckt"-Seite.
    /// </summary>
    [HttpGet("check-in/already-checked-in")]
    public IActionResult AlreadyCheckedIn()
    {
        return View();
    }

    private string GetDefaultErrorMessage(CheckInErrorType errorType)
    {
        return errorType switch
        {
            CheckInErrorType.InvalidToken => "Das Token ist ungültig oder konnte nicht gefunden werden.",
            CheckInErrorType.ExpiredToken => "Das Token ist abgelaufen. Bitte kontaktieren Sie einen Administrator für ein neues Token.",
            CheckInErrorType.UsedToken => "Dieses Token wurde bereits verwendet.",
            CheckInErrorType.RevokedToken => "Dieses Token wurde widerrufen. Bitte kontaktieren Sie einen Administrator.",
            CheckInErrorType.WindowClosed => "Das Check-in-Zeitfenster ist geschlossen.",
            CheckInErrorType.AlreadyCheckedIn => "Ihr Team ist bereits eingecheckt.",
            CheckInErrorType.ServerError => "Es ist ein Serverfehler aufgetreten. Bitte versuchen Sie es später erneut.",
            _ => "Ein Fehler ist aufgetreten."
        };
    }

    private string GetErrorTitle(CheckInErrorType errorType)
    {
        return errorType switch
        {
            CheckInErrorType.InvalidToken => "Ungültiges Token",
            CheckInErrorType.ExpiredToken => "Token abgelaufen",
            CheckInErrorType.UsedToken => "Token bereits verwendet",
            CheckInErrorType.RevokedToken => "Token widerrufen",
            CheckInErrorType.WindowClosed => "Check-in geschlossen",
            CheckInErrorType.AlreadyCheckedIn => "Bereits eingecheckt",
            CheckInErrorType.ServerError => "Serverfehler",
            _ => "Fehler"
        };
    }
}
