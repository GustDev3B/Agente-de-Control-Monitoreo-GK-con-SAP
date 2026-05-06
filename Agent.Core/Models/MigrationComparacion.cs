using System.Text.Json.Serialization;

namespace Agent.Core.Models;

public class MigrationComparacion
{
    [JsonPropertyName("tiendaId")]
    public string TiendaId { get; set; } = string.Empty;

    [JsonPropertyName("ventaGK")]
    public decimal? VentaGK { get; set; }

    [JsonPropertyName("ventaSAP")]
    public decimal? VentaSAP { get; set; }

    [JsonPropertyName("devolucionGK")]
    public decimal? DevolucionGK { get; set; }

    [JsonPropertyName("devolucionSAP")]
    public decimal? DevolucionSAP { get; set; }

    [JsonPropertyName("checked")]
    public bool Checked { get; set; }

    [JsonPropertyName("comentario")]
    public string? Comentario { get; set; }
}
