using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Agent.Core.Interfaces;

namespace Agent.Infrastructure.Services;

/// <summary>
/// LLM real mediante Ollama corriendo en local.
/// Para usar: ollama pull llama3  &amp;&amp;  ollama serve
/// Endpoint:  http://localhost:11434/api/generate
/// </summary>
public class OllamaLLMService : ILLMService
{
    private readonly HttpClient _httpClient;
    private readonly string _model;

    private static readonly JsonSerializerOptions _jsonOpts =
        new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public OllamaLLMService(HttpClient httpClient, string model = "llama3")
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri("http://localhost:11434");
        _httpClient.Timeout = TimeSpan.FromMinutes(3);
        _model = model;
    }

    public async Task<string> AnalizarAsync(string prompt)
    {
        var payload = JsonSerializer.Serialize(
            new { model = _model, prompt, stream = false },
            _jsonOpts);

        using var content = new StringContent(payload, Encoding.UTF8, "application/json");

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.PostAsync("/api/generate", content);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Ollama no responde en http://localhost:11434. " +
                "Verifica que este corriendo ('ollama serve'). " +
                $"Error: {ex.Message}");
        }

        var raw = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(raw);

        if (doc.RootElement.TryGetProperty("response", out var prop))
            return prop.GetString()?.Trim() ?? string.Empty;

        throw new InvalidOperationException(
            $"Ollama devolvio un JSON sin campo 'response': {raw[..Math.Min(200, raw.Length)]}");
    }
}
