using Erp.SharedKernel.Contracts;
using Erp.SharedKernel.Domain;

namespace Erp.Services.Logistics.Domain;

public class Warehouse : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

/// <summary>Stock actual de un producto en un almacén.</summary>
public class StockItem : TenantEntity
{
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public decimal Quantity { get; set; }
    /// <summary>Costo unitario vigente: promedio móvil o último costo según método.</summary>
    public decimal UnitCost { get; set; }
    /// <summary>Ubicación/bin dentro del almacén (pasillo-estante-nivel).</summary>
    public string? Bin { get; set; }
}

/// <summary>Capa de costo de inventario para valorización PEPS/UEPS.</summary>
public class InventoryLayer : TenantEntity
{
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public decimal InitialQuantity { get; set; }
    public decimal RemainingQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public DateTime DateUtc { get; set; } = DateTime.UtcNow;
    public string Reference { get; set; } = string.Empty; // OC-0001, TR-0001, OP-0001…
}

/// <summary>Kardex: cada entrada/salida de inventario.</summary>
public class StockMovement : TenantEntity
{
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public string Type { get; set; } = "In"; // In, Out
    public decimal Quantity { get; set; }
    public decimal? UnitCost { get; set; }
    public string Reference { get; set; } = string.Empty; // OC-0001, AJUSTE, VENTA...
    public DateTime Date { get; set; } = DateTime.UtcNow;
}

public class PurchaseOrder : TenantEntity
{
    public string Number { get; set; } = string.Empty;
    public Guid? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string Status { get; private set; } = "Draft"; // Draft, PendingApproval, Ordered, Received, Rejected, Cancelled
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public string Currency { get; set; } = "PEN";
    /// <summary>Sucursal (maestro en servicio Tenant, referencia sin FK cross-service).</summary>
    public Guid? BranchId { get; set; }
    public List<PurchaseOrderLine> Lines { get; set; } = [];

    public decimal TotalAmount => Lines.Sum(l => l.Quantity * l.UnitPrice);

    /// <summary>
    /// Somete la orden al workflow de aprobación transversal.
    /// Sistemas evalúa sus reglas: sin regla aplicable auto-aprueba,
    /// con regla queda pendiente hasta ApprovalDecided.
    /// </summary>
    public Result Send(string? requestedBy = null)
    {
        if (Status != "Draft") return Result.Failure(new Error("PO.Invalid", "Solo borradores pueden enviarse."));
        if (Lines.Count == 0) return Result.Failure(new Error("PO.Empty", "La orden no tiene líneas."));
        Status = "PendingApproval";
        Raise(new ApprovalRequested
        {
            SourceService = "Logistics",
            EntityType = "PurchaseOrder",
            EntityId = Id,
            Amount = TotalAmount,
            Currency = Currency,
            RequestedBy = requestedBy,
            Description = $"Orden de compra {Number} - {SupplierName}",
            TenantId = TenantId
        });
        return Result.Success();
    }

    /// <summary>Resuelve la aprobación: Approved → Ordered, Rejected → Rejected.</summary>
    public Result ResolveApproval(bool approved)
    {
        if (Status != "PendingApproval")
            return Result.Failure(new Error("PO.Invalid", $"La orden no está pendiente de aprobación ({Status})."));
        Status = approved ? "Ordered" : "Rejected";
        return Result.Success();
    }

    /// <summary>Confirma recepción: genera movimientos de stock y publica PurchaseOrderReceived.</summary>
    public Result Receive(Guid warehouseId)
    {
        if (Status is not ("Draft" or "Ordered"))
            return Result.Failure(new Error("PO.Invalid", $"No se puede recibir una orden en estado {Status}."));

        Status = "Received";
        Raise(new PurchaseOrderReceived
        {
            PurchaseOrderId = Id,
            Number = Number,
            SupplierName = SupplierName,
            TotalAmount = TotalAmount,
            Currency = Currency,
            TenantId = TenantId
        });
        return Result.Success();
    }
}

public class PurchaseOrderLine : TenantEntity
{
    public Guid PurchaseOrderId { get; set; }
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
