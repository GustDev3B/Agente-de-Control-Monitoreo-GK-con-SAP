using Agent.Core.Interfaces;
using Agent.Core.Models;
using Microsoft.Extensions.Logging;

namespace Agent.Tools.Services;

public class NotificationService : INotificationService
{
    private readonly IMigrationApiClient _apiClient;
    private readonly bool                _modoSimulacion;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IMigrationApiClient          apiClient,
        MigrationConfig              config,
        ILogger<NotificationService> logger)
    {
        _apiClient      = apiClient;
        _modoSimulacion = config.ModoSimulacionCorreo;
        _logger         = logger;
    }

    public async Task NotificarAsync(
        string            fecha,
        string            toAddress,
        MigrationAnalisis analisis,
        string            mensaje)
    {
        if (_modoSimulacion)
        {
            Console.WriteLine();
            Console.WriteLine("  ┌─────────────────────────────────────────────────┐");
            Console.WriteLine("  │  📧  SIMULACIÓN DE CORREO                       │");
            Console.WriteLine("  └─────────────────────────────────────────────────┘");
            Console.WriteLine($"  Para    : {toAddress}");
            Console.WriteLine($"  Fecha   : {fecha}");
            Console.WriteLine($"  Estado  : {(analisis.TodoOk ? "✅ Sin discrepancias" : $"⚠ {analisis.CantidadErrores} tiendas con error")}");
            Console.WriteLine($"  Diff    : {analisis.DiferenciaTotal:F2}");
            Console.WriteLine($"  Mensaje : {(mensaje.Length > 200 ? mensaje[..200] + "…" : mensaje)}");
            Console.WriteLine("  [SIMULADO — no se realizó llamada al endpoint]");

            _logger.LogInformation(
                "[SIMULADO] Correo a {To} | Errores={Err} | DiffTotal={Diff:F2} | Mensaje={Msg}",
                toAddress, analisis.CantidadErrores, analisis.DiferenciaTotal,
                mensaje.Length > 150 ? mensaje[..150] + "…" : mensaje);
            return;
        }

        // Modo REAL — llama al endpoint con enviarCorreo=true
        try
        {
            _logger.LogInformation("Enviando correo real a {To}...", toAddress);
            await _apiClient.GetComparacionesAsync(fecha, toAddress, enviarCorreo: true);

            Console.WriteLine($"  📧 Correo enviado a {toAddress}");
            _logger.LogInformation("Correo enviado correctamente a {To}.", toAddress);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar correo a {To}.", toAddress);
            Console.WriteLine($"  ⚠ Error al enviar correo: {ex.Message}");
        }
    }
}
