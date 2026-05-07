using Agent.Core.Interfaces;
using Agent.Core.Models;
using Microsoft.Extensions.Logging;

namespace Agent.Core.Agents;

public class MigrationMonitorAgent : IAgent
{
    private readonly IMigrationApiClient        _apiClient;
    private readonly IMigrationValidationService _validationService;
    private readonly IMigrationMemoryService    _memoryService;
    private readonly ILLMService                _llmService;
    private readonly INotificationService       _notificationService;
    private readonly ILogger<MigrationMonitorAgent> _logger;
    private readonly MigrationConfig            _config;

    private readonly string _sessionId = Guid.NewGuid().ToString("N")[..8];
    private readonly List<MigrationMonitorLog> _memoriaLocal = new();

    public MigrationMonitorAgent(
        IMigrationApiClient         apiClient,
        IMigrationValidationService validationService,
        IMigrationMemoryService     memoryService,
        ILLMService                 llmService,
        INotificationService        notificationService,
        ILogger<MigrationMonitorAgent> logger,
        MigrationConfig             config)
    {
        _apiClient           = apiClient;
        _validationService   = validationService;
        _memoryService       = memoryService;
        _llmService          = llmService;
        _notificationService = notificationService;
        _logger              = logger;
        _config              = config;
    }

    // ──────────────────────────────────────────────────────────
    // ENTRY POINT
    // ──────────────────────────────────────────────────────────
    public async Task ExecuteAsync()
    {
        Cabecera();

        bool              finalizado    = false;
        int               iteracion     = 1;
        MigrationAnalisis? ultimoAnalisis = null;
        string            fecha         = _config.ResolveFecha();

        _logger.LogInformation("Iniciando monitoreo GK→SAP. Session={Session}, Fecha={Fecha}",
            _sessionId, fecha);

        while (!finalizado && iteracion <= _config.MaximoIntentos)
        {
            // ── Verificar horario ─────────────────────────────
            var ahora = TimeOnly.FromDateTime(DateTime.Now);
            if (ahora < _config.HoraInicio || ahora > _config.HoraFin)
            {
                // Calcular exactamente cuánto falta para HoraInicio
                TimeSpan espera;
                if (ahora < _config.HoraInicio)
                    espera = _config.HoraInicio.ToTimeSpan() - ahora.ToTimeSpan();
                else
                    espera = TimeSpan.FromHours(24) - ahora.ToTimeSpan() + _config.HoraInicio.ToTimeSpan();

                var iniciaEn = DateTime.Now.Add(espera);
                Console.WriteLine($"  Fuera del horario de monitoreo ({_config.HoraInicio} - {_config.HoraFin}).");
                Console.WriteLine($"  Iniciará a las {iniciaEn:HH:mm:ss} (en {espera.TotalMinutes:F0} min).\n");
                _logger.LogInformation("Fuera del horario. Esperando hasta {HoraInicio} ({Min:F0} min).", _config.HoraInicio, espera.TotalMinutes);
                await Task.Delay(espera);
                continue;
            }

            Console.WriteLine($"┌─────────────────────────────────────────────────────┐");
            Console.WriteLine($"│  [Iteracion {iteracion,2}]  Session: {_sessionId}           │");
            Console.WriteLine($"└─────────────────────────────────────────────────────┘");

            // ── 1. Consultar endpoint (SIN enviar correo) ─────
            List<MigrationComparacion> comparaciones;
            try
            {
                Console.WriteLine("  [API] Consultando GK → SAP...");
                comparaciones = await _apiClient.GetComparacionesAsync(fecha, _config.ToAddress, enviarCorreo: false);
                Console.WriteLine($"  [API] {comparaciones.Count} tiendas recibidas.");
                _logger.LogInformation("API respondio con {Count} tiendas.", comparaciones.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar endpoint. Iteracion={Iter}", iteracion);
                Console.WriteLine($"  [API] ⚠ Error: {ex.Message}");
                Console.WriteLine($"  Reintentando en {_config.IntervaloMinutos} min(s)...\n");
                await Task.Delay(TimeSpan.FromMinutes(_config.IntervaloMinutos));
                iteracion++;
                continue;
            }

            // ── 2. Validar con lógica propia ──────────────────
            ultimoAnalisis = _validationService.Analizar(comparaciones, _config.Tolerancia);

            Console.WriteLine($"  [VAL] Total tiendas     : {ultimoAnalisis.TotalTiendas}");
            Console.WriteLine($"  [VAL] Tiendas con error : {ultimoAnalisis.CantidadErrores}");
            Console.WriteLine($"  [VAL] Diferencia total  : {ultimoAnalisis.DiferenciaTotal:F2}");

            _logger.LogInformation(
                "Validacion: Total={Total}, Errores={Errores}, DiffTotal={Diff:F2}",
                ultimoAnalisis.TotalTiendas, ultimoAnalisis.CantidadErrores, ultimoAnalisis.DiferenciaTotal);

            if (ultimoAnalisis.TiendasConError.Count > 0)
            {
                Console.WriteLine("  [VAL] Tiendas con discrepancia:");
                foreach (var t in ultimoAnalisis.TiendasConError.Take(5))
                    Console.WriteLine($"        Tienda {t.TiendaId}: GK={t.VentaGK:F2} SAP={t.VentaSAP:F2} Diff={t.Diferencia:F2}");
                if (ultimoAnalisis.TiendasConError.Count > 5)
                    Console.WriteLine($"        ... y {ultimoAnalisis.TiendasConError.Count - 5} más.");
            }

            // ── 3. Recuperar historial ────────────────────────
            var historial = await _memoryService.GetHistorialSesionAsync(_sessionId);

            // ── 4. Construir prompt y consultar LLM ───────────
            Console.WriteLine("  [LLM] Analizando...");
            var prompt    = MigrationPromptBuilder.Construir(ultimoAnalisis, historial);
            var respuesta = await _llmService.AnalizarAsync(prompt);

            // ── 5. Parsear decisión ───────────────────────────
            var decision = MigrationDecisionParser.Parsear(respuesta);

            Console.WriteLine($"  [LLM] Decision : {decision.Tipo}");
            Console.WriteLine($"  [LLM] Mensaje  : {Truncar(decision.Mensaje, 120)}");

            _logger.LogInformation("Decision LLM: {Tipo} | {Mensaje}",
                decision.Tipo, Truncar(decision.Mensaje, 200));

            // ── 6. Guardar en memoria ─────────────────────────
            var log = new MigrationMonitorLog
            {
                SessionId       = _sessionId,
                Timestamp       = DateTime.UtcNow,
                Iteracion       = iteracion,
                TotalTiendas    = ultimoAnalisis.TotalTiendas,
                CantidadErrores = ultimoAnalisis.CantidadErrores,
                Decision        = decision.Tipo.ToString(),
                Mensaje         = Truncar(decision.Mensaje, 600),
                DiferenciaTotal = ultimoAnalisis.DiferenciaTotal
            };
            _memoriaLocal.Add(log);
            await _memoryService.LogAsync(log);

            // ── 7. Actuar según decisión ──────────────────────
            if (decision.Tipo == MigrationDecisionType.Finalizar)
            {
                Console.WriteLine("\n  ✅ El agente decidio FINALIZAR el monitoreo.");
                _logger.LogInformation("Agente FINALIZA. Enviando notificacion.");
                await _notificationService.NotificarAsync(fecha, _config.ToAddress, ultimoAnalisis, decision.Mensaje);
                finalizado = true;
            }
            else
            {
                var proxima = DateTime.Now.AddMinutes(_config.IntervaloMinutos);
                Console.WriteLine($"\n  🔄 REINTENTAR — próxima ejecución: {proxima:HH:mm:ss}");
                _logger.LogInformation("REINTENTAR. Esperando {Min} minuto(s).", _config.IntervaloMinutos);
                await Task.Delay(TimeSpan.FromMinutes(_config.IntervaloMinutos));
            }

            Console.WriteLine();
            iteracion++;
        }

        // ── Límite de intentos alcanzado ──────────────────────
        if (!finalizado)
        {
            Console.WriteLine($"  ⚠ Límite de {_config.MaximoIntentos} intentos alcanzado.");
            _logger.LogWarning("Maximo de intentos alcanzado ({Max}).", _config.MaximoIntentos);

            if (ultimoAnalisis != null)
            {
                var mensajeFinal = $"Máximo de intentos ({_config.MaximoIntentos}) alcanzado. " +
                                   $"{ultimoAnalisis.CantidadErrores} tiendas aún con discrepancias.";
                await _notificationService.NotificarAsync(
                    fecha, _config.ToAddress, ultimoAnalisis, mensajeFinal);
            }
        }

        Separador();
        Console.WriteLine("  MONITOREO FINALIZADO");
        Separador();

        MostrarResumen();
    }

    // ──────────────────────────────────────────────────────────
    // HELPERS
    // ──────────────────────────────────────────────────────────
    private static string Truncar(string texto, int max) =>
        texto.Length <= max ? texto : texto[..max] + "…";

    private void MostrarResumen()
    {
        Console.WriteLine($"\n  RESUMEN DE MEMORIA (sesion: {_sessionId})");
        Console.WriteLine("  ─────────────────────────────────────────────────────");

        foreach (var log in _memoriaLocal)
        {
            Console.WriteLine($"\n  [Iter {log.Iteracion,2}] {log.Timestamp:HH:mm:ss}");
            Console.WriteLine($"    Total tiendas : {log.TotalTiendas}");
            Console.WriteLine($"    Errores       : {log.CantidadErrores}");
            Console.WriteLine($"    Diff total    : {log.DiferenciaTotal:F2}");
            Console.WriteLine($"    Decision      : {log.Decision}");
            Console.WriteLine($"    Mensaje       : {Truncar(log.Mensaje, 100)}");
        }

        Console.WriteLine();
    }

    private static void Cabecera()
    {
        Console.WriteLine("╔═════════════════════════════════════════════════════╗");
        Console.WriteLine("║     MONITOR DE MIGRACIÓN  GK → SAP  -  .NET 9     ║");
        Console.WriteLine("╚═════════════════════════════════════════════════════╝\n");
    }

    private static void Separador() =>
        Console.WriteLine("═══════════════════════════════════════════════════════");

    public IEnumerable<MigrationMonitorLog> GetMemory() => _memoriaLocal;
}
