using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

public class ContactMessage
{
    public int Id { get; set; }
    
    [Required(ErrorMessage = "Name ist erforderlich")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "E-Mail-Adresse ist erforderlich")]
    [EmailAddress(ErrorMessage = "Ungültige E-Mail-Adresse")]
    [StringLength(200)]
    public string Email { get; set; } = string.Empty;
    
    [StringLength(200)]
    public string? Subject { get; set; }
    
    [Required(ErrorMessage = "Nachricht ist erforderlich")]
    [StringLength(2000)]
    public string Message { get; set; } = string.Empty;
    
    public DateTime SentAt { get; set; } = DateTime.Now;
    
    public bool IsRead { get; set; }
    
    [Required(ErrorMessage = "Datenschutzbestätigung ist erforderlich")]
    public bool PrivacyAccepted { get; set; }
}
