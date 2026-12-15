using Erp.SharedKernel.Domain;

namespace Erp.Services.Systems.Domain;

/// <summary>Documento legal de la empresa: contratos, poderes, demandas, acuerdos.</summary>
public class LegalDocument : TenantEntity
{
    public string Type { get; set; } = "Contrato"; // Contrato, Poder, Demanda, Acuerdo, Otro
    public string Title { get; set; } = string.Empty;
    public string Counterparty { get; set; } = string.Empty;
    public DateTime? SignedAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public decimal? Amount { get; set; }
    public string Status { get; private set; } = "Vigente"; // Vigente, Cerrado, Rescindido
    public string? Notes { get; set; }

    /// <summary>Vigente y vence dentro de 30 días.</summary>
    public bool IsExpiringSoon => Status == "Vigente" && ExpiresAtUtc is { } e
        && e <= DateTime.UtcNow.AddDays(30);

    public bool IsExpired => Status == "Vigente" && ExpiresAtUtc is { } e && e < DateTime.UtcNow;

    public void Close(string status) { if (Status == "Vigente") Status = status; }
}
