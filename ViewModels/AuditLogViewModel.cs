namespace BreakerTournament.ViewModels;

public class AuditLogViewModel
{
    public List<AuditLogEntry> Entries { get; set; } = new();
    
    // Filter
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public string? UserFilter { get; set; }
    public string? RoleFilter { get; set; }
    public string? ActionFilter { get; set; }
    public string? EntityFilter { get; set; }
    public int? EntityIdFilter { get; set; }
    
    // Pagination
    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; }
    public int PageSize { get; set; } = 50;
    public int TotalEntries { get; set; }
    
    // Distinct values für Dropdowns
    public List<string> AvailableActions { get; set; } = new();
    public List<string> AvailableEntities { get; set; } = new();
    public List<string> AvailableRoles { get; set; } = new();
    public List<string> AvailableUsers { get; set; } = new();
}

public class AuditLogEntry
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string? UserName { get; set; }
    public string? UserRole { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Entity { get; set; } = string.Empty;
    public int? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddressHash { get; set; }
}
