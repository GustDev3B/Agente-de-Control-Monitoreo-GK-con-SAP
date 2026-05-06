namespace Agent.Core.Models;

public class MigrationAnalisis
{
    public int TotalTiendas    { get; set; }
    public int CantidadErrores { get; set; }
    public decimal DiferenciaTotal { get; set; }
    public List<TiendaDiscrepancia> TiendasConError { get; set; } = new();
    public bool TodoOk => CantidadErrores == 0;
}
