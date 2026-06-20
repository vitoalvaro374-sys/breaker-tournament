using BreakerTournament.Models;

namespace BreakerTournament.Services;

public interface ITeamService
{
    Task<IEnumerable<Team>> GetAllTeamsAsync();
    Task<IEnumerable<Team>> GetApprovedTeamsAsync();
    Task<Team?> GetTeamByIdAsync(int id);
    Task<Team> CreateTeamAsync(Team team);
    Task UpdateTeamAsync(Team team);
    Task DeleteTeamAsync(int id);
    Task ApproveTeamAsync(int id);
    Task RejectTeamAsync(int id);
    Task<int> GetApprovedTeamCountAsync();
}
