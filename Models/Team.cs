using System.ComponentModel.DataAnnotations;

namespace BreakerTournament.Models;

public class Team
{
    public int Id { get; set; }
    
    [Required(ErrorMessage = "Teamname ist erforderlich")]
    [StringLength(100, ErrorMessage = "Teamname darf maximal 100 Zeichen lang sein")]
    public string TeamName { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Kürzel ist erforderlich")]
    [StringLength(10, ErrorMessage = "Kürzel darf maximal 10 Zeichen lang sein")]
    public string Tag { get; set; } = string.Empty;
    
    [StringLength(1000)]
    public string? Description { get; set; }
    
    public string? LogoPath { get; set; }
    
    [Required(ErrorMessage = "Captain-Name ist erforderlich")]
    [StringLength(100)]
    public string CaptainName { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "E-Mail-Adresse ist erforderlich")]
    [EmailAddress(ErrorMessage = "Ungültige E-Mail-Adresse")]
    [StringLength(200)]
    public string CaptainEmail { get; set; } = string.Empty;
    
    [StringLength(100)]
    public string? DiscordName { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    
    public RegistrationStatus Status { get; set; } = RegistrationStatus.Pending;
    
    public ICollection<Player> Players { get; set; } = new List<Player>();
    
    public ICollection<Match> HomeMatches { get; set; } = new List<Match>();
    
    public ICollection<Match> AwayMatches { get; set; } = new List<Match>();
}

public enum RegistrationStatus
{
    Pending,
    Approved,
    Rejected
}
