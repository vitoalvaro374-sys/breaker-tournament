using BreakerTournament.Models;

namespace BreakerTournament.ViewModels;

/// <summary>
/// ViewModel für die Admin-Check-in-Übersicht
/// </summary>
public class CheckInsOverviewViewModel
{
    public List<CheckInOverviewItem> CheckIns { get; set; } = new();
    public List<Tournament> Tournaments { get; set; } = new();
    public List<string> Rounds { get; set; } = new();
    
    // Filter
    public int? SelectedTournamentId { get; set; }
    public DateTime? SelectedDate { get; set; }
    public string? SelectedRound { get; set; }
    public MatchStatus? SelectedMatchStatus { get; set; }
    public CheckInFilterStatus? SelectedCheckInStatus { get; set; }
    public bool ShowOnlyRequiresReview { get; set; }
}

public class CheckInOverviewItem
{
    public int MatchId { get; set; }
    public DateTime? MatchDate { get; set; }
    public string Round { get; set; } = string.Empty;
    public string Team1Name { get; set; } = string.Empty;
    public string Team2Name { get; set; } = string.Empty;
    public int? Team1Id { get; set; }
    public int? Team2Id { get; set; }
    
    // Check-in Status
    public string Team1CheckInStatus { get; set; } = "Ausstehend";
    public string Team2CheckInStatus { get; set; } = "Ausstehend";
    public string Team1CheckInBadgeClass { get; set; } = "bg-secondary";
    public string Team2CheckInBadgeClass { get; set; } = "bg-secondary";
    
    // Gesamtstatus
    public MatchReadinessStatus ReadinessStatus { get; set; }
    public string ReadinessStatusText { get; set; } = string.Empty;
    public string ReadinessStatusBadgeClass { get; set; } = "bg-secondary";
    
    // Zeitfenster
    public DateTime? CheckInWindowClose { get; set; }
    public TimeSpan? TimeUntilClose { get; set; }
    public bool IsCheckInWindowOpen { get; set; }
    public bool IsCheckInWindowExpired { get; set; }
    
    // Match-Status
    public MatchStatus MatchStatus { get; set; }
    public string MatchStatusText { get; set; } = string.Empty;
    
    // Flags
    public bool RequiresManualReview { get; set; }
    public bool HasActiveTokens { get; set; }
}

public enum CheckInFilterStatus
{
    All,
    WaitingForBoth,
    Team1Ready,
    Team2Ready,
    BothReady,
    Late,
    RequiresReview
}

/// <summary>
/// ViewModel für Admin-Detailansicht eines Match-Check-ins
/// </summary>
public class CheckInAdminDetailViewModel
{
    // Match-Informationen
    public int MatchId { get; set; }
    public string Round { get; set; } = string.Empty;
    public DateTime? MatchDateTime { get; set; }
    public MatchStatus MatchStatus { get; set; }
    public int BestOf { get; set; }
    public string? StreamLink { get; set; }
    
    // Teams
    public int? Team1Id { get; set; }
    public string Team1Name { get; set; } = "TBD";
    public string Team1Tag { get; set; } = string.Empty;
    public int? Team2Id { get; set; }
    public string Team2Name { get; set; } = "TBD";
    public string Team2Tag { get; set; } = string.Empty;
    
    // Check-in Daten
    public MatchCheckInDetailInfo? Team1CheckIn { get; set; }
    public MatchCheckInDetailInfo? Team2CheckIn { get; set; }
    
    // Token-Informationen (ohne das Token selbst!)
    public TokenInfo? Team1Token { get; set; }
    public TokenInfo? Team2Token { get; set; }
    
    // Bereitschaftsstatus
    public MatchReadinessInfo ReadinessInfo { get; set; } = null!;
    
    // Zeitfenster
    public DateTime? CheckInOpensAt { get; set; }
    public DateTime? CheckInClosesAt { get; set; }
    public bool IsCheckInWindowOpen { get; set; }
    public bool IsCheckInWindowExpired { get; set; }
    
    // Audit-Historie
    public List<AuditEntry> AuditHistory { get; set; } = new();
    
    // Flags für Berechtigungen
    public bool UserIsAdministrator { get; set; }
    public bool UserIsModerator { get; set; }
    
    // Turnier
    public string TournamentName { get; set; } = string.Empty;
}

public class MatchCheckInDetailInfo
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public DateTime CheckedInAt { get; set; }
    public MatchCheckInStatus Status { get; set; }
    public string? CheckedInBy { get; set; }
    public string? Notes { get; set; }
}

public class TokenInfo
{
    public int TokenId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsExpired { get; set; }
    public bool IsRevoked { get; set; }
    public bool IsUsed { get; set; }
    public DateTime? UsedAt { get; set; }
    
    // Niemals das echte Token!
    public string TokenPreview => "••••••••";
}

public class AuditEntry
{
    public DateTime Timestamp { get; set; }
    public string Action { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
}

/// <summary>
/// ViewModel für manuellen Check-in
/// </summary>
public class ManualCheckInViewModel
{
    public int MatchId { get; set; }
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public bool MarkAsLate { get; set; }
}

/// <summary>
/// ViewModel für Check-in zurücksetzen
/// </summary>
public class ResetCheckInViewModel
{
    public int MatchId { get; set; }
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// ViewModel für Default Win (nur Administrator)
/// </summary>
public class DefaultWinViewModel
{
    public int MatchId { get; set; }
    public string Round { get; set; } = string.Empty;
    public string Team1Name { get; set; } = string.Empty;
    public string Team2Name { get; set; } = string.Empty;
    public int? Team1Id { get; set; }
    public int? Team2Id { get; set; }
    public int BestOf { get; set; }
    
    // Eingabe
    public int WinnerTeamId { get; set; }
    public string Reason { get; set; } = string.Empty;
    
    // Berechnet
    public int WinnerScore => (BestOf / 2) + 1; // z.B. 2 bei BO3, 3 bei BO5
    public int LoserScore => 0;
}

/// <summary>
/// ViewModel für Token-Verwaltung
/// </summary>
public class TokenManagementViewModel
{
    public int MatchId { get; set; }
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public bool HasActiveToken { get; set; }
    public string Action { get; set; } = string.Empty; // "Generate", "Revoke", "Renew"
}
