using System.Text;
using Agent.Core.Models;

namespace Agent.Core.Agents;

public static class MigrationPromptBuilder
{
    public static string Construir(MigrationAnalisis analisis, List<MigrationMonitorLog> historial)
    {
        var sb = new StringBuilder();

        sb.AppendLine("Eres un agente de monitoreo de migración GK → SAP.");
        sb.AppendLine();
        sb.AppendLine($"Se analizaron {analisis.TotalTiendas} tiendas.");
        sb.AppendLine($"{analisis.CantidadErrores} tienen discrepancias entre GK y SAP.");
        sb.AppendLine($"Diferencia total acumulada: {analisis.DiferenciaTotal:F2}");
        sb.AppendLine();

        if (analisis.TiendasConError.Count > 0)
        {
            sb.AppendLine("Tiendas con discrepancia:");
            foreach (var t in analisis.TiendasConError.Take(10))
                sb.AppendLine($"  Tienda {t.TiendaId}: GK={t.VentaGK:F2}, SAP={t.VentaSAP:F2}, Diff={t.Diferencia:F2}, Checked={t.Checked}");
            if (analisis.TiendasConError.Count > 10)
                sb.AppendLine($"  ... y {analisis.TiendasConError.Count - 10} más.");
            sb.AppendLine();
        }

        if (historial.Count > 0)
        {
            sb.AppendLine("Historial de iteraciones anteriores:");
            foreach (var h in historial.TakeLast(5))
                sb.AppendLine($"  [Iter {h.Iteracion}] Errores={h.CantidadErrores}, DiffTotal={h.DiferenciaTotal:F2}, Decision={h.Decision}");
            sb.AppendLine();
        }

        sb.AppendLine("Reglas de decision (seguir en orden):");
        sb.AppendLine("1. Si CantidadErrores > 0 → responde REINTENTAR");
        sb.AppendLine("2. Si CantidadErrores = 0 → responde FINALIZAR");
        sb.AppendLine();
        sb.AppendLine("IMPORTANTE: Responde exactamente con este formato:");
        sb.AppendLine("ACCION: REINTENTAR o FINALIZAR");
        sb.AppendLine("MENSAJE: un resumen claro en lenguaje humano de la situación actual");

        return sb.ToString();
    }
}
