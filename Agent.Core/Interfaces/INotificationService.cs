using Agent.Core.Models;

namespace Agent.Core.Interfaces;

public interface INotificationService
{
    Task NotificarAsync(
        string            fecha,
        string            toAddress,
        MigrationAnalisis analisis,
        string            mensaje);
}
