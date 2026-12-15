using Erp.SharedKernel.Domain;

namespace Erp.Services.Accounting.Domain;

/// <summary>Activo fijo con depreciación lineal mensual que se asienta en contabilidad.</summary>
public class FixedAsset : TenantEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "General"; // Muebles, Equipos, Vehículos, Inmuebles…
    public DateOnly AcquisitionDate { get; set; }
    public decimal Cost { get; set; }
    public decimal SalvageValue { get; set; }
    public int UsefulLifeMonths { get; set; }
    public decimal AccumulatedDepreciation { get; private set; }
    public string Status { get; private set; } = "Active"; // Active, FullyDepreciated, Disposed

    /// <summary>Base depreciable = costo - valor residual.</summary>
    public decimal DepreciableBase => Cost - SalvageValue;
    public decimal MonthlyDepreciation => UsefulLifeMonths <= 0 ? 0 : DepreciableBase / UsefulLifeMonths;
    public decimal BookValue => Cost - AccumulatedDepreciation;

    /// <summary>Devuelve el monto a depreciar este período (tope en la base depreciable).</summary>
    public decimal Depreciate()
    {
        var amount = Math.Min(MonthlyDepreciation, DepreciableBase - AccumulatedDepreciation);
        AccumulatedDepreciation += amount;
        if (AccumulatedDepreciation >= DepreciableBase)
            Status = "FullyDepreciated";
        return amount;
    }

    public void Dispose_() => Status = "Disposed";
}
