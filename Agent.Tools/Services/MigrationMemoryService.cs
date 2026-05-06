using Agent.Core.Interfaces;
using Agent.Core.Models;
using Agent.Tools.Data;
using Microsoft.EntityFrameworkCore;

namespace Agent.Tools.Services;

public class MigrationMemoryService : IMigrationMemoryService
{
    private readonly AgentDbContext _context;

    public MigrationMemoryService(AgentDbContext context) => _context = context;

    public async Task LogAsync(MigrationMonitorLog log)
    {
        _context.MigrationMonitorLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public Task<List<MigrationMonitorLog>> GetHistorialSesionAsync(string sessionId) =>
        _context.MigrationMonitorLogs
            .Where(l => l.SessionId == sessionId)
            .OrderBy(l => l.Iteracion)
            .ToListAsync();
}
