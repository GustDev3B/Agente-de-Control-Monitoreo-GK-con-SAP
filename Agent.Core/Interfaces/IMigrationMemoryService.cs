using Agent.Core.Models;

namespace Agent.Core.Interfaces;

public interface IMigrationMemoryService
{
    Task LogAsync(MigrationMonitorLog log);
    Task<List<MigrationMonitorLog>> GetHistorialSesionAsync(string sessionId);
}
