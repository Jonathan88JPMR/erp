using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Erp.Infrastructure.Tenancy;

/// <summary>
/// Parámetros operativos de la empresa actual (moneda, tasas de impuesto,
/// método de costeo, series) leídos del servicio Tenant. Caché de 5 min.
/// Devuelve vacío si no hay tenant o el servicio no responde.
/// </summary>
public interface ICompanyParameters
{
    Task<IReadOnlyDictionary<string, JsonElement>> GetAsync(CancellationToken ct = default);

    async Task<decimal?> GetDecimalAsync(string key, CancellationToken ct = default)
        => (await GetAsync(ct)).TryGetValue(key, out var v) && v.TryGetDecimal(out var d) ? d : null;

    async Task<string?> GetStringAsync(string key, CancellationToken ct = default)
        => (await GetAsync(ct)).TryGetValue(key, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() : null;
}

public sealed class TenantCompanyParameters(
    IHttpClientFactory httpClientFactory,
    IHttpContextAccessor httpContextAccessor,
    ITenantContext tenantContext,
    IMemoryCache cache,
    IConfiguration configuration,
    ILogger<TenantCompanyParameters> logger) : ICompanyParameters
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    public async Task<IReadOnlyDictionary<string, JsonElement>> GetAsync(CancellationToken ct = default)
    {
        if (!tenantContext.HasTenant)
            return new Dictionary<string, JsonElement>();

        var key = $"company-parameters:{tenantContext.TenantId}";
        if (cache.TryGetValue(key, out IReadOnlyDictionary<string, JsonElement>? cached) && cached is not null)
            return cached;

        var result = await FetchAsync(ct);
        cache.Set(key, result, CacheTtl);
        return result;
    }

    private async Task<IReadOnlyDictionary<string, JsonElement>> FetchAsync(CancellationToken ct)
    {
        try
        {
            var baseUrl = configuration["TenantService:BaseUrl"] ?? "http://localhost:5102";
            var client = httpClientFactory.CreateClient("tenant");

            var jwt = httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
            var request = new HttpRequestMessage(HttpMethod.Get,
                $"{baseUrl}/api/companies/{tenantContext.TenantId}/parameters");
            if (!string.IsNullOrEmpty(jwt))
                request.Headers.TryAddWithoutValidation("Authorization", jwt);
            request.Headers.TryAddWithoutValidation("X-Tenant-Id", tenantContext.TenantId.ToString());

            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Tenant devolvió {Status} al leer parámetros de {Tenant}",
                    (int)response.StatusCode, tenantContext.TenantId);
                return new Dictionary<string, JsonElement>();
            }

            var body = await response.Content.ReadFromJsonAsync<ParametersResponse>(ct);
            if (string.IsNullOrWhiteSpace(body?.Parameters))
                return new Dictionary<string, JsonElement>();

            return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(body.Parameters)
                   ?? new Dictionary<string, JsonElement>();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudieron leer los parámetros de la empresa");
            return new Dictionary<string, JsonElement>();
        }
    }

    private sealed record ParametersResponse(Guid Id, string? Parameters);
}
