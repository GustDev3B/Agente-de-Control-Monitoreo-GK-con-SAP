namespace Agent.Core.Models;

public class MigrationMonitorLog
{
    public int      Id              { get; set; }
    public string   SessionId       { get; set; } = string.Empty;
    public DateTime Timestamp       { get; set; }
    public int      Iteracion       { get; set; }
    public int      TotalTiendas    { get; set; }
    public int      CantidadErrores { get; set; }
    public string   Decision        { get; set; } = string.Empty;
    public string   Mensaje         { get; set; } = string.Empty;
    public decimal  DiferenciaTotal { get; set; }
}
