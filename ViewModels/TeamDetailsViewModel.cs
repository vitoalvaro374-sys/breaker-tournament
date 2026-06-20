using BreakerTournament.Models;

namespace BreakerTournament.ViewModels;

public class TeamDetailsViewModel
{
    public int Id { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string Tag { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? LogoPath { get; set; }
    public string CaptainName { get; set; } = string.Empty;
    public string? CaptainDiscord { get; set; }
    
    public List<PlayerDisplayViewModel> MainPlayers { get; set; } = new();
    public List<PlayerDisplayViewModel> Substitutes { get; set; } = new();
    
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int TotalMatches { get; set; }
    
    public List<MatchDisplayViewModel> RecentMatches { get; set; } = new();
    public MatchDisplayViewModel? NextMatch { get; set; }
}

public class PlayerDisplayViewModel
{
    public string DisplayName { get; set; } = string.Empty;
    public string RiotId { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public bool IsSubstitute { get; set; }
}

public class MatchDisplayViewModel
{
    public int Id { get; set; }
    public string Round { get; set; } = string.Empty;
    public DateTime? ScheduledTime { get; set; }
    public string Team1Name { get; set; } = string.Empty;
    public string Team2Name { get; set; } = string.Empty;
    public int? Team1Score { get; set; }
    public int? Team2Score { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsHomeTeam { get; set; }
}
