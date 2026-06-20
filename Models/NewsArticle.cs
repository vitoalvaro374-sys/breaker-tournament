using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

public class NewsArticle
{
    public int Id { get; set; }
    
    [Required(ErrorMessage = "Titel ist erforderlich")]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;
    
    [StringLength(250)]
    public string Slug { get; set; } = string.Empty;
    
    [StringLength(500)]
    public string? Excerpt { get; set; }
    
    [Required(ErrorMessage = "Inhalt ist erforderlich")]
    public string Content { get; set; } = string.Empty;
    
    public string? ImagePath { get; set; }
    
    public DateTime PublishedAt { get; set; } = DateTime.Now;
    
    public bool IsPublished { get; set; } = true;
    
    [StringLength(100)]
    public string Author { get; set; } = "Admin";
}
