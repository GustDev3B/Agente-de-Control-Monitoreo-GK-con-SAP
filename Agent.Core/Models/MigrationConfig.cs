namespace Agent.Core.Models;

public class MigrationConfig
{
    public int      IntervaloMinutos      { get; set; } = 2;
    public TimeOnly HoraInicio            { get; set; } = new(9, 0);
    public TimeOnly HoraFin               { get; set; } = new(18, 0);
    public int      MaximoIntentos        { get; set; } = 10;
    public decimal  Tolerancia            { get; set; } = 0.01m;
    public bool     ModoSimulacionCorreo  { get; set; } = true;
    public string   ToAddress             { get; set; } = string.Empty;
    public string   EndpointUrl           { get; set; } = string.Empty;

    /// <summary>
    /// Fecha a monitorear en formato yyyy-MM-dd. Si está vacío usa la fecha de hoy.
    /// </summary>
    public string   FechaMonitoreo        { get; set; } = string.Empty;

    public string ResolveFecha() =>
        string.IsNullOrWhiteSpace(FechaMonitoreo)
            ? DateTime.Today.ToString("yyyy-MM-dd")
            : FechaMonitoreo;
}
