using Agent.Core.Interfaces;

namespace Agent.Infrastructure.Services;

/// <summary>
/// Fallback inteligente cuando Ollama no está disponible.
/// Simula un LLM que respeta el protocolo RECALCULAR / VALIDAR / FINALIZAR.
/// </summary>
public class LLMServiceMock : ILLMService
{
    public async Task<string> AnalizarAsync(string prompt)
    {
        await Task.Delay(60);

        var p = prompt.ToLowerInvariant();

        // Si hay ventas pendientes de recalcular
        if (ContieneAlguno(p, ["inconsistencia", "diferencia", "inconsistentes="])
            && !ContieneAlguno(p, ["inconsistentes=0"]))
        {
            return
                "RECALCULAR: Se detectan ventas con diferencia superior al 5% entre " +
                "TotalOriginal y TotalCalculado. Procedo a corregir los totales.";
        }

        // Si hay ventas recalculadas sin validar
        if (ContieneAlguno(p, ["recalculadas pendientes", "recalculada"]))
        {
            return
                "VALIDAR: Existen ventas recalculadas que deben ser verificadas " +
                "antes de cerrar el proceso.";
        }

        // Si el contexto indica que ya todo está correcto
        if (ContieneAlguno(p, ["inconsistentes=0", "todas las ventas"]) ||
            ContieneAlguno(p, ["validadas correctamente", "validadas ok"]))
        {
            return
                "FINALIZAR: Todas las inconsistencias han sido corregidas y validadas. " +
                "El proceso contable esta completo.";
        }

        // Fallback genérico — pide más análisis
        return
            "RECALCULAR: El estado actual requiere revision. " +
            "Iniciando analisis de inconsistencias.";
    }

    private static bool ContieneAlguno(string texto, string[] terminos)
        => terminos.Any(t => texto.Contains(t, StringComparison.OrdinalIgnoreCase));
}
