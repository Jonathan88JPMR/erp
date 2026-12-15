using System.Text.Json;
using Erp.Infrastructure.Tenancy;

namespace Erp.Services.Sales.Application;

/// <summary>
/// Reglas de impuestos efectivas por empresa: parte de Sales:Taxes (appsettings)
/// y sobreescribe la tasa/nombre de GRAVADA con taxRate/taxName de
/// Company.Parameters (servicio Tenant). Así cada empresa puede operar con
/// IGV 18%, IVA 21% u otra tasa sin reconfigurar el servicio.
/// </summary>
public class EffectiveTaxEngine(IConfiguration configuration, ICompanyParameters companyParameters)
{
    public async Task<List<TaxRule>> GetRulesAsync(CancellationToken ct)
    {
        var rules = TaxEngine.GetRules(configuration);
        var parameters = await companyParameters.GetAsync(ct);

        if (parameters.TryGetValue("taxRate", out var rateEl) && rateEl.TryGetDecimal(out var rate))
        {
            var name = parameters.TryGetValue("taxName", out var nameEl)
                && nameEl.ValueKind == JsonValueKind.String ? nameEl.GetString() : null;
            rules = rules.Select(r => r.Code == "GRAVADA"
                ? r with { Rate = rate, Name = name ?? r.Name }
                : r).ToList();
        }
        return rules;
    }

    public async Task<TaxRule> ResolveAsync(string taxCode, CancellationToken ct)
    {
        var rules = await GetRulesAsync(ct);
        return rules.FirstOrDefault(r => r.Code.Equals(taxCode, StringComparison.OrdinalIgnoreCase))
               ?? rules[0];
    }

    /// <summary>Calcula neto e impuesto de una línea (precio unitario neto).</summary>
    public async Task<(decimal net, decimal tax, TaxRule rule)> CalcLineAsync(
        string taxCode, decimal quantity, decimal unitPrice, CancellationToken ct)
    {
        var rule = await ResolveAsync(taxCode, ct);
        var net = Math.Round(quantity * unitPrice, 2);
        var tax = Math.Round(net * rule.Rate, 2);
        return (net, tax, rule);
    }
}
