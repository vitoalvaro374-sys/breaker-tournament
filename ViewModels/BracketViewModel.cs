namespace BreakerTournament.ViewModels;

public class BracketViewModel
{
    public string TournamentName { get; set; } = string.Empty;
    public int TotalTeams { get; set; }
    public List<BracketRound> Rounds { get; set; } = new();
}

public class BracketRound
{
    public string RoundName { get; set; } = string.Empty;
    public int RoundNumber { get; set; }
    public List<BracketMatch> Matches { get; set; } = new();
}

public class BracketMatch
{
    public int MatchId { get; set; }
    public string Team1Name { get; set; } = "Noch offen";
    public string Team2Name { get; set; } = "Noch offen";
    public int? Team1Score { get; set; }
    public int? Team2Score { get; set; }
    public int? WinnerTeamId { get; set; }
    public int? Team1Id { get; set; }
    public int? Team2Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? ScheduledTime { get; set; }
    public bool IsCompleted { get; set; }
    
    public bool Team1IsWinner => WinnerTeamId.HasValue && Team1Id.HasValue && WinnerTeamId == Team1Id;
    public bool Team2IsWinner => WinnerTeamId.HasValue && Team2Id.HasValue && WinnerTeamId == Team2Id;
}

public class ScheduleViewModel
{
    public List<ScheduleMatch> Matches { get; set; } = new();
    public List<string> AvailableRounds { get; set; } = new();
    public List<TeamFilterItem> AvailableTeams { get; set; } = new();
    
    public string? SelectedRound { get; set; }
    public int? SelectedTeamId { get; set; }
    public string? SelectedStatus { get; set; }
}

public class ScheduleMatch
{
    public int Id { get; set; }
    public string Round { get; set; } = string.Empty;
    public DateTime? ScheduledTime { get; set; }
    public string Team1Name { get; set; } = "TBD";
    public string Team2Name { get; set; } = "TBD";
    public int? Team1Id { get; set; }
    public int? Team2Id { get; set; }
    public int Team1Score { get; set; }
    public int Team2Score { get; set; }
    public int BestOf { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? StreamLink { get; set; }
    public int? WinnerTeamId { get; set; }
    public bool IsCompleted { get; set; }
    public bool IsUpcoming { get; set; }
    public bool IsLive { get; set; }
    
    // Bereitschaftsinformationen
    public Models.MatchReadinessInfo? ReadinessInfo { get; set; }
}

public class TeamFilterItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
