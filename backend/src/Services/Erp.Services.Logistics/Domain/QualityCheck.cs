using Erp.SharedKernel.Domain;

namespace Erp.Services.Logistics.Domain;

/// <summary>Inspección de calidad sobre recepción de compra u orden de producción.</summary>
public class QualityCheck : TenantEntity
{
    public string Number { get; set; } = string.Empty; // QC-000001
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public string Type { get; set; } = "Recepcion"; // Recepcion, Produccion
    public string? Reference { get; set; } // OC-000001, OP-000001
    public decimal Quantity { get; set; }
    public string Result { get; private set; } = "Pending"; // Pending, Passed, Failed
    public string? Inspector { get; set; }
    public string? Notes { get; set; }

    public void SetResult(string result, string? notes)
    {
        Result = result == "Failed" ? "Failed" : "Passed";
        Notes = notes ?? Notes;
    }
}
