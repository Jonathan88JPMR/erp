using Erp.SharedKernel.Domain;

namespace Erp.Services.Logistics.Domain;

/// <summary>Lista de materiales (BOM): componentes necesarios para fabricar un producto.</summary>
public class BillOfMaterial : TenantEntity
{
    /// <summary>Producto terminado.</summary>
    public Guid ProductId { get; set; }
    public string? Notes { get; set; }
    public List<BillOfMaterialLine> Lines { get; set; } = [];
}

public class BillOfMaterialLine : TenantEntity
{
    public Guid BillOfMaterialId { get; set; }
    /// <summary>Componente (materia prima/insumo).</summary>
    public Guid ComponentProductId { get; set; }
    /// <summary>Cantidad de componente por unidad de producto terminado.</summary>
    public decimal Quantity { get; set; }
}

/// <summary>Orden de producción: al completarse consume insumos e ingresa el producto terminado.</summary>
public class ProductionOrder : TenantEntity
{
    public string Number { get; set; } = string.Empty;
    /// <summary>Producto terminado a fabricar.</summary>
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
    public Guid WarehouseId { get; set; }
    public string Status { get; private set; } = "Planned"; // Planned, Completed, Cancelled
    public DateTime? CompletedAtUtc { get; private set; }

    public Result Complete()
    {
        if (Status != "Planned")
            return Result.Failure(new Error("ProductionOrder.Closed", $"La orden ya está {Status}."));
        Status = "Completed";
        CompletedAtUtc = DateTime.UtcNow;
        return Result.Success();
    }

    public Result Cancel()
    {
        if (Status != "Planned")
            return Result.Failure(new Error("ProductionOrder.Closed", $"La orden ya está {Status}."));
        Status = "Cancelled";
        return Result.Success();
    }
}
