using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Erp.Services.CRM.Infrastructure;

/// <summary>
/// Cliente para Evolution API (WhatsApp no oficial, multi-instancia).
/// Config: EvolutionApi:BaseUrl, EvolutionApi:ApiKey.
/// Docs: https://doc.evolution-api.com
/// </summary>
public class EvolutionApiClient
{
    private readonly HttpClient _http;
    private readonly ILogger<EvolutionApiClient> _logger;

    public EvolutionApiClient(HttpClient http, IConfiguration config, ILogger<EvolutionApiClient> logger)
    {
        _http = http;
        _logger = logger;
        _http.BaseAddress = new Uri(config["EvolutionApi:BaseUrl"] ?? "http://localhost:8080");
        var apiKey = config["EvolutionApi:ApiKey"] ?? "dev-api-key";
        if (!_http.DefaultRequestHeaders.Contains("apikey"))
            _http.DefaultRequestHeaders.Add("apikey", apiKey);
    }

    /// <summary>Envía un mensaje de texto por una instancia de WhatsApp.</summary>
    public async Task<bool> SendTextAsync(string instance, string phoneNumber, string text, CancellationToken ct = default)
    {
        var number = phoneNumber.Replace("+", "").Replace(" ", "");
        var payload = new { number, text };
        var response = await _http.PostAsJsonAsync($"/message/sendText/{instance}", payload, ct);
        if (!response.IsSuccessStatusCode)
            _logger.LogWarning("Evolution API respondió {Status} al enviar a {Number}", response.StatusCode, number);
        return response.IsSuccessStatusCode;
    }

    /// <summary>Crea una instancia de WhatsApp (devuelve QR para emparejar).</summary>
    public async Task<string?> CreateInstanceAsync(string instance, CancellationToken ct = default)
    {
        var payload = new { instanceName = instance, integration = "WHATSAPP-BAILEYS" };
        var response = await _http.PostAsJsonAsync("/instance/create", payload, ct);
        return response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync(ct) : null;
    }
}
