namespace Agent.Core.Models;

public class TiendaDiscrepancia
{
    public string TiendaId    { get; set; } = string.Empty;
    public decimal? VentaGK    { get; set; }
    public decimal? VentaSAP   { get; set; }
    public decimal Diferencia { get; set; }
    public bool Checked       { get; set; }
    public string? Comentario { get; set; }
}
