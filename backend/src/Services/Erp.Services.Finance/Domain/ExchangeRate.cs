using Erp.SharedKernel.Domain;

namespace Erp.Services.Finance.Domain;

/// <summary>Tipo de cambio entre monedas (multi-moneda).</summary>
public class ExchangeRate : TenantEntity
{
    public string FromCurrency { get; set; } = string.Empty; // USD
    public string ToCurrency { get; set; } = string.Empty;   // PEN
    public decimal Rate { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
}
