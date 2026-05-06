using Agent.Core.Interfaces;
using Agent.Core.Models;

namespace Agent.Tools.Services;

public class MigrationValidationService : IMigrationValidationService
{
    public MigrationAnalisis Analizar(List<MigrationComparacion> comparaciones, decimal tolerancia)
    {
        var tiendasConError = new List<TiendaDiscrepancia>();
        decimal diferenciaTotal = 0;

        foreach (var c in comparaciones)
        {
            // Si algún valor es null → tienda inválida automáticamente
            if (c.VentaGK == null || c.VentaSAP == null)
            {
                tiendasConError.Add(new TiendaDiscrepancia
                {
                    TiendaId   = c.TiendaId,
                    VentaGK    = c.VentaGK,
                    VentaSAP   = c.VentaSAP,
                    Diferencia = 0,
                    Checked    = c.Checked,
                    Comentario = c.Comentario ?? "Dato faltante en SAP o GK"
                });
                continue;
            }

            var diferencia = Math.Abs(c.VentaGK.Value - c.VentaSAP.Value);
            diferenciaTotal += diferencia;

            // Válida solo si: checked=true Y diferencia dentro de tolerancia
            var valida = c.Checked && diferencia < tolerancia;

            if (!valida)
            {
                tiendasConError.Add(new TiendaDiscrepancia
                {
                    TiendaId   = c.TiendaId,
                    VentaGK    = c.VentaGK,
                    VentaSAP   = c.VentaSAP,
                    Diferencia = diferencia,
                    Checked    = c.Checked,
                    Comentario = c.Comentario
                });
            }
        }

        return new MigrationAnalisis
        {
            TotalTiendas    = comparaciones.Count,
            CantidadErrores = tiendasConError.Count,
            DiferenciaTotal = diferenciaTotal,
            TiendasConError = tiendasConError
        };
    }
}
