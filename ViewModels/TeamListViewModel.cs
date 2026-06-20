namespace BreakerTournament.ViewModels;

public class TeamListViewModel
{
    public int Id { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string Tag { get; set; } = string.Empty;
    public string? LogoPath { get; set; }
    public string CaptainName { get; set; } = string.Empty;
    public int PlayerCount { get; set; }
    public string StatusDisplay { get; set; } = string.Empty;
}
