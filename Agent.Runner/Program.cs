using Agent.Core.Agents;
using Agent.Core.Interfaces;
using Agent.Core.Models;
using Agent.Infrastructure.Services;
using Agent.Tools.Clients;
using Agent.Tools.Data;
using Agent.Tools.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

// ── Configuracion ──────────────────────────────────────────────────────────
var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .Build();

var connString  = config.GetConnectionString("AgentDB")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:AgentDB en appsettings.json");
var llmProvider = config["LLM:Provider"] ?? "Mock";

// ── Serilog ────────────────────────────────────────────────────────────────
var seqUrl = config["Seq:Url"] ?? "http://localhost:5341";

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    // Silenciar logs internos de EF Core y HttpClient
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("System.Net.Http",               Serilog.Events.LogEventLevel.Warning)
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.Seq(seqUrl)
    .Enrich.WithProperty("Application", "MonitorMigracionGkSap")
    .CreateLogger();

// ── Dependency Injection ───────────────────────────────────────────────────
var services = new ServiceCollection();

services.AddLogging(b => b.ClearProviders().AddSerilog(Log.Logger));
services.AddDbContext<AgentDbContext>(o => o.UseSqlServer(connString));

// ── LLM ───────────────────────────────────────────────────────────────────
if (llmProvider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
{
    services.AddHttpClient<ILLMService, OllamaLLMService>(client =>
    {
        client.BaseAddress = new Uri(config["LLM:OllamaUrl"] ?? "http://localhost:11434");
        client.Timeout     = TimeSpan.FromMinutes(3);
    });
    Console.WriteLine($"  LLM: Ollama ({config["LLM:OllamaModel"] ?? "llama3"})");
}
else
{
    services.AddScoped<ILLMService, LLMServiceMock>();
    Console.WriteLine("  LLM: Mock");
}

// ── MigrationMonitor config ────────────────────────────────────────────────
var migCfg = new MigrationConfig();
config.GetSection("MigrationMonitor").Bind(migCfg);
if (TimeOnly.TryParse(config["MigrationMonitor:HoraInicio"], out var hi)) migCfg.HoraInicio = hi;
if (TimeOnly.TryParse(config["MigrationMonitor:HoraFin"],    out var hf)) migCfg.HoraFin    = hf;
services.AddSingleton(migCfg);

// ── Servicios ─────────────────────────────────────────────────────────────
services.AddHttpClient<IMigrationApiClient, MigrationApiClient>()
        .ConfigureHttpClient(c => c.Timeout = TimeSpan.FromSeconds(30));

services.AddScoped<IMigrationValidationService, MigrationValidationService>();
services.AddScoped<IMigrationMemoryService,     MigrationMemoryService>();
services.AddScoped<INotificationService,        NotificationService>();

services.AddScoped<IAgent>(sp => new MigrationMonitorAgent(
    sp.GetRequiredService<IMigrationApiClient>(),
    sp.GetRequiredService<IMigrationValidationService>(),
    sp.GetRequiredService<IMigrationMemoryService>(),
    sp.GetRequiredService<ILLMService>(),
    sp.GetRequiredService<INotificationService>(),
    sp.GetRequiredService<ILogger<MigrationMonitorAgent>>(),
    migCfg));

Console.WriteLine($"  Agente  : Monitor de Migración GK → SAP");
Console.WriteLine($"  Intervalo: {migCfg.IntervaloMinutos} min | Horario: {migCfg.HoraInicio}-{migCfg.HoraFin} | Max: {migCfg.MaximoIntentos} intentos");
Console.WriteLine($"  Correo  : {(migCfg.ModoSimulacionCorreo ? "SIMULADO" : "REAL")} → {migCfg.ToAddress}");

var provider = services.BuildServiceProvider();

// ── Crear / actualizar base de datos ──────────────────────────────────────
Console.Write("  Inicializando SQL Server (LocalDB)...");
using (var scope = provider.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AgentDbContext>();
    await db.Database.EnsureCreatedAsync();

    // Crear tabla si no existe (para BDs ya existentes)
    await db.Database.ExecuteSqlRawAsync(@"
        IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='MigrationMonitorLogs' AND xtype='U')
        CREATE TABLE MigrationMonitorLogs (
            Id              INT IDENTITY(1,1) PRIMARY KEY,
            SessionId       NVARCHAR(32)   NOT NULL,
            Timestamp       DATETIME2      NOT NULL,
            Iteracion       INT            NOT NULL,
            TotalTiendas    INT            NOT NULL,
            CantidadErrores INT            NOT NULL,
            Decision        NVARCHAR(50)   NOT NULL,
            Mensaje         NVARCHAR(1000) NULL,
            DiferenciaTotal DECIMAL(18,2)  NOT NULL,
            INDEX IX_MML_SessionId (SessionId)
        )");
}
Console.WriteLine(" OK\n");

// ── Ejecutar agente ────────────────────────────────────────────────────────
Log.Information("Iniciando Monitor de Migración GK→SAP. Session iniciada.");
using (var scope = provider.CreateScope())
{
    var agent = scope.ServiceProvider.GetRequiredService<IAgent>();
    await agent.ExecuteAsync();
}

Log.Information("Monitor finalizado.");
Log.CloseAndFlush();
