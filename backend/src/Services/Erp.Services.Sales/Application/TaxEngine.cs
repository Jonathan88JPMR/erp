using Microsoft.Extensions.Configuration;

namespace Erp.Services.Sales.Application;

public record TaxRule(string Code, string Name, decimal Rate);

/// <summary>
/// Motor de impuestos configurable por empresa/vía appsettings (Sales:Taxes).
/// Permite rubros/países distintos: IGV 18%, IVA 21%, exonerados, etc.
/// Los precios de línea son NETOS; el impuesto se agrega encima.
/// </summary>
public static class TaxEngine
{
    public static List<TaxRule> GetRules(IConfiguration configuration)
    {
        var rules = configuration.GetSection("Sales:Taxes")
            .GetChildren()
            .Select(c => new TaxRule(
                c["Code"] ?? "GRAVADA",
                c["Name"] ?? "IGV",
                decimal.TryParse(c["Rate"], System.Globalization.CultureInfo.InvariantCulture, out var r) ? r : 0m))
            .ToList();

        if (rules.Count == 0)
            rules.Add(new TaxRule("GRAVADA", "IGV", 0.18m));

        return rules;
    }

    public static TaxRule Resolve(IConfiguration configuration, string taxCode)
        => GetRules(configuration).FirstOrDefault(r => r.Code.Equals(taxCode, StringComparison.OrdinalIgnoreCase))
           ?? GetRules(configuration).First();

    /// <summary>Calcula neto e impuesto de una línea (precio unitario neto).</summary>
    public static (decimal net, decimal tax, TaxRule rule) CalcLine(
        IConfiguration configuration, string taxCode, decimal quantity, decimal unitPrice)
    {
        var rule = Resolve(configuration, taxCode);
        var net = Math.Round(quantity * unitPrice, 2);
        var tax = Math.Round(net * rule.Rate, 2);
        return (net, tax, rule);
    }
}
