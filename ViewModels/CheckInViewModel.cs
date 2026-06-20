using BreakerTournament.Models;

namespace BreakerTournament.ViewModels;

/// <summary>
/// ViewModel für die Token-basierte Check-in-Seite.
/// WICHTIG: Enthält niemals das Token im Klartext (nur bei der initialen URL-Validierung).
/// </summary>
public class CheckInViewModel
{
    public int TokenId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string OpponentName { get; set; } = string.Empty;
    public string TournamentName { get; set; } = string.Empty;
    public string Round { get; set; } = string.Empty;
    public DateTime? MatchDateTime { get; set; }
    public DateTime CheckInOpensAt { get; set; }
    public DateTime CheckInClosesAt { get; set; }
    public MatchCheckInStatus? CurrentCheckInStatus { get; set; }
    public bool IsCheckInOpen { get; set; }
    public bool IsAlreadyCheckedIn { get; set; }
}

/// <summary>
/// ViewModel für Check-in-Fehlermeldungen.
/// </summary>
public class CheckInErrorViewModel
{
    public string ErrorMessage { get; set; } = string.Empty;
    public string? ErrorTitle { get; set; }
    public CheckInErrorType ErrorType { get; set; }
}

public enum CheckInErrorType
{
    InvalidToken,
    ExpiredToken,
    UsedToken,
    RevokedToken,
    WindowClosed,
    AlreadyCheckedIn,
    ServerError
}
