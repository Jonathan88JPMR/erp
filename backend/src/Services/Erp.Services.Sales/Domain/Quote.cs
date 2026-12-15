using Erp.SharedKernel.Domain;

namespace Erp.Services.Sales.Domain;

/// <summary>Cotización comercial: primer documento del ciclo de ventas.</summary>
public class Quote : TenantEntity
{
    public string Number { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Currency { get; set; } = "PEN";
    public DateOnly ValidUntil { get; set; }
    public string Status { get; private set; } = "Draft"; // Draft, Sent, Accepted, Rejected, Expired
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }

    public List<QuoteLine> Lines { get; set; } = [];

    public void Recalculate()
    {
        Subtotal = Lines.Sum(l => l.NetAmount);
        TaxAmount = Lines.Sum(l => l.TaxAmount);
        Total = Subtotal + TaxAmount;
    }

    public Result Send()
        => Transition("Draft", "Sent", "Quote.NotDraft", "Solo se puede enviar un borrador.");

    public Result Accept()
        => Transition("Sent", "Accepted", "Quote.NotSent", "Solo se puede aceptar una cotización enviada.");

    public Result Reject()
        => Transition("Sent", "Rejected", "Quote.NotSent", "Solo se puede rechazar una cotización enviada.");

    private Result Transition(string from, string to, string code, string message)
    {
        if (Status != from)
            return Result.Failure(new Error(code, message));
        Status = to;
        return Result.Success();
    }
}

public class QuoteLine : TenantEntity
{
    public Guid QuoteId { get; set; }
    public Quote? Quote { get; set; }
    public Guid? ProductId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    /// <summary>Código de impuesto: GRAVADA, EXONERADA, INAFECTA (configurable en Sales:Taxes).</summary>
    public string TaxCode { get; set; } = "GRAVADA";
    public decimal NetAmount { get; set; }
    public decimal TaxAmount { get; set; }
}
