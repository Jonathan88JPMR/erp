using Erp.SharedKernel.Domain;

namespace Erp.Services.Logistics.Domain;

/// <summary>
/// Transferencia de mercadería entre almacenes.
/// Draft → InTransit (despacho, sale stock del origen) → Received (ingreso al destino).
/// </summary>
public class WarehouseTransfer : TenantEntity
{
    public string Number { get; set; } = string.Empty; // TR-000001
    public Guid FromWarehouseId { get; set; }
    public Guid ToWarehouseId { get; set; }
    public string Status { get; private set; } = "Draft"; // Draft, InTransit, Received, Cancelled
    public DateTime? DispatchedAtUtc { get; private set; }
    public DateTime? ReceivedAtUtc { get; private set; }
    public string? Notes { get; set; }

    public List<WarehouseTransferLine> Lines { get; set; } = [];

    public Result Dispatch()
    {
        if (Status != "Draft")
            return Result.Failure(new Error("Transfer.Invalid", $"No se puede despachar una transferencia en estado {Status}."));
        if (Lines.Count == 0)
            return Result.Failure(new Error("Transfer.Empty", "La transferencia no tiene líneas."));
        Status = "InTransit";
        DispatchedAtUtc = DateTime.UtcNow;
        return Result.Success();
    }

    public Result Receive()
    {
        if (Status != "InTransit")
            return Result.Failure(new Error("Transfer.Invalid", $"No se puede recibir una transferencia en estado {Status}."));
        Status = "Received";
        ReceivedAtUtc = DateTime.UtcNow;
        return Result.Success();
    }

    public Result Cancel()
    {
        if (Status != "Draft")
            return Result.Failure(new Error("Transfer.Invalid", $"Solo se puede anular en borrador ({Status})."));
        Status = "Cancelled";
        return Result.Success();
    }
}

public class WarehouseTransferLine : TenantEntity
{
    public Guid TransferId { get; set; }
    public WarehouseTransfer? Transfer { get; set; }
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
    /// <summary>Costo unitario valorizado al despachar (PEPS/UEPS/promedio).</summary>
    public decimal? UnitCost { get; set; }
}
