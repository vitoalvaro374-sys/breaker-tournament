using Microsoft.EntityFrameworkCore;
using BreakerTournament.Data;
using BreakerTournament.Models;

namespace BreakerTournament.Services;

public class TeamService : ITeamService
{
    private readonly ApplicationDbContext _context;

    public TeamService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Team>> GetAllTeamsAsync()
    {
        return await _context.Teams
            .Include(t => t.Players)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Team>> GetApprovedTeamsAsync()
    {
        return await _context.Teams
            .Include(t => t.Players)
            .Where(t => t.Status == RegistrationStatus.Approved)
            .OrderBy(t => t.TeamName)
            .ToListAsync();
    }

    public async Task<Team?> GetTeamByIdAsync(int id)
    {
        return await _context.Teams
            .Include(t => t.Players)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<Team> CreateTeamAsync(Team team)
    {
        _context.Teams.Add(team);
        await _context.SaveChangesAsync();
        return team;
    }

    public async Task UpdateTeamAsync(Team team)
    {
        _context.Teams.Update(team);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteTeamAsync(int id)
    {
        var team = await _context.Teams.FindAsync(id);
        if (team != null)
        {
            _context.Teams.Remove(team);
            await _context.SaveChangesAsync();
        }
    }

    public async Task ApproveTeamAsync(int id)
    {
        var team = await _context.Teams.FindAsync(id);
        if (team != null)
        {
            team.Status = RegistrationStatus.Approved;
            await _context.SaveChangesAsync();
        }
    }

    public async Task RejectTeamAsync(int id)
    {
        var team = await _context.Teams.FindAsync(id);
        if (team != null)
        {
            team.Status = RegistrationStatus.Rejected;
            await _context.SaveChangesAsync();
        }
    }

    public async Task<int> GetApprovedTeamCountAsync()
    {
        return await _context.Teams
            .Where(t => t.Status == RegistrationStatus.Approved)
            .CountAsync();
    }
}
