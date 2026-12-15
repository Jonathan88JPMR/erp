using Erp.SharedKernel.Contracts;
using Erp.SharedKernel.Domain;

namespace Erp.Services.Sales.Domain;

/// <summary>Comprobante de pago emitido (factura, boleta, nota de crédito).</summary>
public class Invoice : TenantEntity
{
    public string DocumentType { get; set; } = "Factura"; // Factura, Boleta, NotaCredito
    public string Series { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty; // F001-00000001
    public Guid? SalesOrderId { get; set; }
    public Guid? CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerTaxId { get; set; } = string.Empty;
    public string Currency { get; set; } = "PEN";
    public string Status { get; private set; } = "Draft"; // Draft, Issued, Void
    public int CreditDays { get; set; } = 30;
    public string TaxName { get; set; } = "IGV";
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }
    public DateTime? IssuedAtUtc { get; private set; }
    /// <summary>Estado ante SUNAT: null (no enviado), Pending, Sent, Accepted, Rejected, Error.</summary>
    public string? SunatStatus { get; set; }
    /// <summary>Sucursal (maestro en servicio Tenant, referencia sin FK cross-service).</summary>
    public Guid? BranchId { get; set; }
    /// <summary>Comprobante origen cuando es NotaCredito/NotaDebito.</summary>
    public Guid? ReferenceInvoiceId { get; set; }
    public string? ReferenceNumber { get; set; }
    /// <summary>Motivo de la nota (catálogo SUNAT 09/10, texto libre).</summary>
    public string? ReferenceReason { get; set; }

    public List<InvoiceLine> Lines { get; set; } = [];

    public void Recalculate()
    {
        Subtotal = Lines.Sum(l => l.NetAmount);
        TaxAmount = Lines.Sum(l => l.TaxAmount);
        Total = Subtotal + TaxAmount;
    }

    /// <summary>Emite el comprobante: lo vuelve inmutable y publica InvoiceIssued.</summary>
    public Result Issue()
    {
        if (Status == "Issued")
            return Result.Failure(new Error("Invoice.AlreadyIssued", "El comprobante ya fue emitido."));
        if (Status == "Void")
            return Result.Failure(new Error("Invoice.Void", "El comprobante está anulado."));
        if (Lines.Count == 0 || Total <= 0)
            return Result.Failure(new Error("Invoice.Empty", "El comprobante no tiene líneas o total cero."));

        Status = "Issued";
        IssuedAtUtc = DateTime.UtcNow;

        Raise(new InvoiceIssued
        {
            TenantId = TenantId,
            InvoiceId = Id,
            Number = Number,
            DocumentType = DocumentType,
            CustomerId = CustomerId,
            CustomerName = CustomerName,
            NetAmount = Subtotal,
            TaxAmount = TaxAmount,
            Total = Total,
            Currency = Currency,
            TaxName = TaxName,
            CreditDays = CreditDays,
            Lines = Lines.Select(l => new InvoiceIssuedLine
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice
            }).ToList(),
            ReferenceInvoiceId = ReferenceInvoiceId
        });
        return Result.Success();
    }

    public Result Void()
    {
        if (Status != "Issued")
            return Result.Failure(new Error("Invoice.NotIssued", "Solo se anula un comprobante emitido."));
        Status = "Void";
        return Result.Success();
    }
}

public class InvoiceLine : TenantEntity
{
    public Guid InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public Guid? ProductId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string TaxCode { get; set; } = "GRAVADA";
    public string TaxName { get; set; } = string.Empty;
    public decimal TaxRate { get; set; }
    public decimal NetAmount { get; set; }
    public decimal TaxAmount { get; set; }
}
