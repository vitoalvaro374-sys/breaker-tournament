using Microsoft.AspNetCore.Mvc;
using BreakerTournament.Data;
using BreakerTournament.Models;
using BreakerTournament.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace BreakerTournament.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var tournament = await _context.Tournaments.FirstOrDefaultAsync();
        var recentNews = await _context.NewsArticles
            .Where(n => n.IsPublished)
            .OrderByDescending(n => n.PublishedAt)
            .Take(3)
            .ToListAsync();
        
        var approvedTeamCount = await _context.Teams
            .Where(t => t.Status == RegistrationStatus.Approved)
            .CountAsync();

        var upcomingMatches = await _context.Matches
            .Include(m => m.Team1)
            .Include(m => m.Team2)
            .Where(m => m.Status == MatchStatus.Scheduled && m.ScheduledTime > DateTime.Now)
            .OrderBy(m => m.ScheduledTime)
            .Take(3)
            .ToListAsync();

        ViewBag.Tournament = tournament;
        ViewBag.RecentNews = recentNews;
        ViewBag.TeamCount = approvedTeamCount;
        ViewBag.UpcomingMatches = upcomingMatches;

        return View();
    }

    public IActionResult TournamentInfo()
    {
        return View();
    }

    public IActionResult Rules()
    {
        return View();
    }

    public async Task<IActionResult> Contact()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(ContactMessage model)
    {
        if (ModelState.IsValid)
        {
            model.SentAt = DateTime.UtcNow;
            model.IsRead = false;
            _context.ContactMessages.Add(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Ihre Nachricht wurde erfolgreich gesendet! Wir melden uns in Kürze bei Ihnen.";
            return RedirectToAction(nameof(Contact));
        }
        return View(model);
    }

    public IActionResult Imprint()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel 
        { 
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier 
        });
    }

    [Route("NotFound")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult NotFoundPage()
    {
        Response.StatusCode = 404;
        return View("NotFound");
    }
}
