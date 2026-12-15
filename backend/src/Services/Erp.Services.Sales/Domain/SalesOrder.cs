using Erp.SharedKernel.Domain;

namespace Erp.Services.Sales.Domain;

/// <summary>Pedido de venta confirmado (origen: cotización aceptada o directo).</summary>
public class SalesOrder : TenantEntity
{
    public string Number { get; set; } = string.Empty;
    public Guid? QuoteId { get; set; }
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Currency { get; set; } = "PEN";
    public string Status { get; private set; } = "Draft"; // Draft, Confirmed, Invoiced, Cancelled
    public int CreditDays { get; set; } = 30;
    /// <summary>Sucursal (maestro en servicio Tenant, referencia sin FK cross-service).</summary>
    public Guid? BranchId { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }

    public List<SalesOrderLine> Lines { get; set; } = [];

    public void Recalculate()
    {
        Subtotal = Lines.Sum(l => l.NetAmount);
        TaxAmount = Lines.Sum(l => l.TaxAmount);
        Total = Subtotal + TaxAmount;
    }

    public Result Confirm()
    {
        if (Status != "Draft")
            return Result.Failure(new Error("SalesOrder.NotDraft", "Solo se confirma un pedido en borrador."));
        if (Lines.Count == 0)
            return Result.Failure(new Error("SalesOrder.Empty", "El pedido no tiene líneas."));
        Status = "Confirmed";
        return Result.Success();
    }

    public Result MarkInvoiced()
    {
        if (Status != "Confirmed")
            return Result.Failure(new Error("SalesOrder.NotConfirmed", "Solo se factura un pedido confirmado."));
        Status = "Invoiced";
        return Result.Success();
    }

    public Result Cancel()
    {
        if (Status is "Invoiced" or "Cancelled")
            return Result.Failure(new Error("SalesOrder.Closed", "El pedido ya está cerrado."));
        Status = "Cancelled";
        return Result.Success();
    }
}

public class SalesOrderLine : TenantEntity
{
    public Guid SalesOrderId { get; set; }
    public SalesOrder? SalesOrder { get; set; }
    public Guid? ProductId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string TaxCode { get; set; } = "GRAVADA";
    public decimal NetAmount { get; set; }
    public decimal TaxAmount { get; set; }
}
