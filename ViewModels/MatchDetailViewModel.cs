using BreakerTournament.Models;

namespace BreakerTournament.ViewModels;

/// <summary>
/// ViewModel für die öffentliche Matchdetailseite.
/// Enthält keine sensiblen Daten (Tokens, E-Mails, etc.).
/// </summary>
public class MatchDetailViewModel
{
    public int MatchId { get; set; }
    public string Round { get; set; } = string.Empty;
    public DateTime? MatchDateTime { get; set; }
    
    // Team-Informationen
    public string Team1Name { get; set; } = string.Empty;
    public string Team1Tag { get; set; } = string.Empty;
    public string? Team1Logo { get; set; }
    
    public string Team2Name { get; set; } = string.Empty;
    public string Team2Tag { get; set; } = string.Empty;
    public string? Team2Logo { get; set; }
    
    // Match-Status
    public MatchStatus MatchStatus { get; set; }
    public string MatchStatusText => MatchStatus switch
    {
        MatchStatus.Scheduled => "Geplant",
        MatchStatus.InProgress => "Läuft",
        MatchStatus.Completed => "Abgeschlossen",
        MatchStatus.Cancelled => "Abgesagt",
        MatchStatus.Postponed => "Verschoben",
        _ => "Unbekannt"
    };
    
    // Ergebnis
    public int? Team1Score { get; set; }
    public int? Team2Score { get; set; }
    public bool HasResult => Team1Score.HasValue && Team2Score.HasValue;
    
    // Bereitschaftsinformationen
    public MatchReadinessInfo ReadinessInfo { get; set; } = new();
    
    // Stream-Link
    public string? StreamLink { get; set; }
    
    // Turnier-Informationen
    public string TournamentName { get; set; } = string.Empty;
    public int TournamentId { get; set; }
}
