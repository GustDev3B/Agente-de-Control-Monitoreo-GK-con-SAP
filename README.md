# Monitor de Migración GK → SAP — .NET 9

Agente de IA que monitorea la migración de ventas de GK a SAP mediante un **loop iterativo** guiado por un LLM (Ollama). Consulta un endpoint real, valida las comparaciones tienda por tienda y decide automáticamente si reintentar o finalizar.

## Estructura del proyecto

```
AgentSolution/
├── Agent.Core/           Modelos, interfaces, agente y lógica de prompts
├── Agent.Tools/          Cliente HTTP, servicios, EF Core + SQL Server
├── Agent.Infrastructure/ Implementaciones de LLM (Mock y Ollama)
└── Agent.Runner/         Consola, DI, punto de entrada
```

## Características

- **Agent Loop real**: `while` guiado por el LLM — decide REINTENTAR o FINALIZAR
- **Endpoint real**: consulta `http://10.10.0.20:2304/MigrationControl/Sap/...`
- **Validación determinista**: código valida `checked==true AND abs(GK-SAP) < tolerancia`
- **LLM desacoplado**: Mock (fallback) u Ollama sin cambiar código
- **Memoria persistente**: tabla `MigrationMonitorLogs` con historial por sesión
- **Notificación**: simulada (consola) o real (llama al endpoint con `enviarCorreo=true`)
- **Logs estructurados**: Serilog → Consola + Seq (`http://localhost:5341`)
- **Horario configurable**: solo monitorea dentro de la ventana `HoraInicio`–`HoraFin`
- **Arquitectura limpia**: Agent.Core sin referencias externas, DI completo

## Ejecución

```bash
dotnet run --project Agent.Runner
```

## Configuración (`Agent.Runner/appsettings.json`)

| Clave | Descripción |
|---|---|
| `LLM:Provider` | `"Ollama"` o `"Mock"` |
| `LLM:OllamaModel` | Modelo a usar (ej. `"llama3"`) |
| `MigrationMonitor:IntervaloMinutos` | Minutos entre iteraciones |
| `MigrationMonitor:HoraInicio` | Inicio del horario de monitoreo |
| `MigrationMonitor:HoraFin` | Fin del horario de monitoreo |
| `MigrationMonitor:MaximoIntentos` | Límite de iteraciones |
| `MigrationMonitor:Tolerancia` | Diferencia aceptable entre GK y SAP |
| `MigrationMonitor:ModoSimulacionCorreo` | `true` = no envía correo real |
| `MigrationMonitor:ToAddress` | Destinatario del correo |
| `MigrationMonitor:FechaMonitoreo` | Fecha a consultar (`yyyy-MM-dd`). Vacío = hoy |
| `Seq:Url` | URL del servidor Seq para logs |

## Dependencias entre proyectos

```
Agent.Runner  →  Agent.Core + Agent.Tools + Agent.Infrastructure
Agent.Tools   →  Agent.Core
Agent.Infrastructure → Agent.Core
Agent.Core    →  (ninguna — solo define interfaces)
```

## Base de datos

SQL Server LocalDB. Tabla única:

**MigrationMonitorLogs** — `Id, SessionId, Timestamp, Iteracion, TotalTiendas, CantidadErrores, Decision, Mensaje, DiferenciaTotal`

Se crea automáticamente al iniciar el agente si no existe.

## Flujo del agent loop

```
appsettings.json (fecha, horario, tolerancia)
        │
        ▼
┌──────────────────────────────────────────────┐
│  while (!finalizado && iter <= MaxIntentos)  │
│                                              │
│  1. Verificar horario (HoraInicio-HoraFin)   │
│  2. GET endpoint → List<MigrationComparacion>│
│  3. Validar: checked + abs(GK-SAP)<tolerancia│
│  4. Recuperar historial sesión (BD)          │
│  5. MigrationPromptBuilder.Construir()       │
│  6. LLMService.AnalizarAsync()               │
│  7. MigrationDecisionParser.Parsear()        │
│  8. MemoryService.LogAsync()                 │
│  9. FINALIZAR → NotificarAsync → salir       │
│     REINTENTAR → Task.Delay → siguiente iter │
└──────────────────────────────────────────────┘
        │
        ▼
Resumen en consola + logs en Seq + registro en BD
```
