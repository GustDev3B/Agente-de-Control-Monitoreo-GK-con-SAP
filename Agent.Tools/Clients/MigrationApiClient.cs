using System.Text.Json;
using System.Text.Json.Serialization;
using Agent.Core.Interfaces;
using Agent.Core.Models;
using Microsoft.Extensions.Logging;

namespace Agent.Tools.Clients;

public class MigrationApiClient : IMigrationApiClient
{
    private readonly HttpClient _httpClient;
    private readonly string     _endpointUrl;
    private readonly ILogger<MigrationApiClient> _logger;

    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition      = JsonIgnoreCondition.WhenWritingNull
    };

    public MigrationApiClient(HttpClient httpClient, MigrationConfig config, ILogger<MigrationApiClient> logger)
    {
        _httpClient  = httpClient;
        _endpointUrl = config.EndpointUrl;
        _logger      = logger;
    }

    public async Task<List<MigrationComparacion>> GetComparacionesAsync(
        string fecha,
        string toAddress,
        bool   enviarCorreo)
    {
        var url = $"{_endpointUrl}?fecha={Uri.EscapeDataString(fecha)}" +
                  $"&toAddress={Uri.EscapeDataString(toAddress)}" +
                  $"&enviarCorreo={enviarCorreo.ToString().ToLower()}";

        _logger.LogDebug("GET {Url}", url);

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        _logger.LogDebug("Respuesta raw (primeros 500 chars): {Json}", json.Length > 500 ? json[..500] : json);

        // Parsear el documento una sola vez
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // Caso 1: root es array directo  [ {...}, {...} ]
        if (root.ValueKind == JsonValueKind.Array)
        {
            return JsonSerializer.Deserialize<List<MigrationComparacion>>(json, _jsonOpts) ?? new();
        }

        // Caso 2: objeto envuelto  { "data": [...] }  (u otras propiedades comunes)
        foreach (var propName in new[] { "data", "items", "result", "tiendas", "resumen" })
        {
            if (root.TryGetProperty(propName, out var prop) && prop.ValueKind == JsonValueKind.Array)
            {
                var lista = JsonSerializer.Deserialize<List<MigrationComparacion>>(prop.GetRawText(), _jsonOpts);
                if (lista != null) return lista;
            }
        }

        _logger.LogWarning("No se encontraron tiendas en la respuesta. JSON: {Json}", json[..Math.Min(300, json.Length)]);
        return new();
    }
}
