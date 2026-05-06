using Agent.Core.Models;

namespace Agent.Core.Interfaces;

public interface IMigrationApiClient
{
    Task<List<MigrationComparacion>> GetComparacionesAsync(
        string fecha,
        string toAddress,
        bool   enviarCorreo);
}
