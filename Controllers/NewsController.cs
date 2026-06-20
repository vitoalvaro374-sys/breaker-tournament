using Microsoft.AspNetCore.Mvc;
using BreakerTournament.Data;
using BreakerTournament.Models;
using Microsoft.EntityFrameworkCore;

namespace BreakerTournament.Controllers;

public class NewsController : Controller
{
    private readonly ApplicationDbContext _context;

    public NewsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var news = await _context.NewsArticles
            .Where(n => n.IsPublished)
            .OrderByDescending(n => n.PublishedAt)
            .ToListAsync();
        
        return View(news);
    }

    public async Task<IActionResult> Details(string? slug, int? id)
    {
        if (string.IsNullOrEmpty(slug) && !id.HasValue)
        {
            return NotFound();
        }

        NewsArticle? article;
        
        if (!string.IsNullOrEmpty(slug))
        {
            article = await _context.NewsArticles
                .FirstOrDefaultAsync(n => n.Slug == slug && n.IsPublished);
        }
        else
        {
            article = await _context.NewsArticles
                .FirstOrDefaultAsync(n => n.Id == id && n.IsPublished);
        }

        if (article == null)
        {
            return NotFound();
        }

        return View(article);
    }
}
