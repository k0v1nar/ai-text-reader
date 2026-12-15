using System.Net.Http.Json;
using System.Text.Json;

namespace AIBookReader.AiWorker.Ollama;

public sealed record OllamaResult(string Text, string? DoneReason);
public sealed record GenerationOverrides(double? Temperature = null, double? RepeatPenalty = null);

public sealed class OllamaClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _cfg;
    private readonly ILogger<OllamaClient> _log;

    public OllamaClient(HttpClient http, IConfiguration cfg, ILogger<OllamaClient> log)
    {
        _http = http;
        _cfg = cfg;
        _log = log;
        _http.BaseAddress = new Uri(cfg["Ollama:BaseUrl"] ?? "http://localhost:11434");
    }

    public async Task<OllamaResult> GenerateAsync(
        string prompt, CancellationToken ct, GenerationOverrides? overrides = null)
    {
        var model = _cfg["Ollama:Model"] ?? "kaelri/hy-mt2:1.8b-q8_0";

        var body = new
        {
            model,
            prompt,
            stream = false,
            keep_alive = _cfg["Ollama:KeepAlive"] ?? "30m",
            options = new
            {
                temperature = overrides?.Temperature ?? _cfg.GetValue("Ollama:Temperature", 0.7),
                top_p = _cfg.GetValue("Ollama:TopP", 0.6),
                top_k = _cfg.GetValue("Ollama:TopK", 20),
                repeat_penalty = overrides?.RepeatPenalty ?? _cfg.GetValue("Ollama:RepeatPenalty", 1.05),
                num_ctx = _cfg.GetValue("Ollama:NumCtx", 8192),
                num_predict = _cfg.GetValue("Ollama:NumPredict", 4096)
            }
        };

        using var resp = await _http.PostAsJsonAsync("/api/generate", body, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var err = await resp.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Ollama returned {(int)resp.StatusCode}: {err}");
        }

        var json = await resp.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        var text = json.GetProperty("response").GetString() ?? string.Empty;
        var reason = json.TryGetProperty("done_reason", out var r) ? r.GetString() : null;

        return new OllamaResult(text, reason);
    }
}