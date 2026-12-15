using Erp.SharedKernel.Domain;

namespace Erp.SharedKernel.Contracts;

/// <summary>Base para eventos que viajan entre microservicios por el bus.</summary>
public abstract record IntegrationEvent : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public string EventType => GetType().Name;
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
    public Guid TenantId { get; init; }
}

/// <summary>Tesorería registró un cobro/pago de cliente.</summary>
public record PaymentReceived : IntegrationEvent
{
    public Guid PaymentId { get; init; }
    public string Reference { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "PEN";
    public string Method { get; init; } = string.Empty;
    public string? CustomerName { get; init; }
    /// <summary>Cliente al que pertenece el cobro (referencia a CRM sin FK cross-service).</summary>
    public Guid? CustomerId { get; init; }
    /// <summary>CxC específica a imputar; null = cascada por antigüedad.</summary>
    public Guid? ReceivableId { get; init; }
}

/// <summary>Logística valorizó la salida de stock de una venta (PEPS/UEPS/promedio).</summary>
public record CostOfGoodsSold : IntegrationEvent
{
    public Guid InvoiceId { get; init; }
    public string Number { get; init; } = string.Empty;
    /// <summary>Costo total de la mercadería vendida (positivo en venta, negativo en NC).</summary>
    public decimal TotalCost { get; init; }
    public string Currency { get; init; } = "PEN";
    public string CostingMethod { get; init; } = string.Empty;
}

/// <summary>Solicitud transversal de notificación a usuario(s) (la persiste Sistemas).</summary>
public record NotificationRequested : IntegrationEvent
{
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string Type { get; init; } = "Info"; // Info, Warning, Success, Error
    /// <summary>Usuario destino; null = broadcast a la empresa.</summary>
    public string? TargetUserId { get; init; }
}

/// <summary>Contabilidad contabilizó un asiento.</summary>
public record JournalEntryPosted : IntegrationEvent
{
    public Guid JournalEntryId { get; init; }
    public string Number { get; init; } = string.Empty;
    public decimal TotalDebit { get; init; }
    public decimal TotalCredit { get; init; }
    public string Description { get; init; } = string.Empty;
}

/// <summary>CRM cerró una oportunidad como ganada (venta).</summary>
public record OpportunityWon : IntegrationEvent
{
    public Guid OpportunityId { get; init; }
    public Guid CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "USD";
}

/// <summary>Logística recibió mercadería de una orden de compra.</summary>
public record PurchaseOrderReceived : IntegrationEvent
{
    public Guid PurchaseOrderId { get; init; }
    public string Number { get; init; } = string.Empty;
    public string? SupplierName { get; init; }
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = "PEN";
}

/// <summary>RRHH cerró una planilla (gasto por remuneraciones).</summary>
public record EmployeePayrollClosed : IntegrationEvent
{
    public Guid PayrollId { get; init; }
    public string Period { get; init; } = string.Empty;
    public decimal GrossAmount { get; init; }
    public decimal NetAmount { get; init; }
}

/// <summary>Ventas emitió un comprobante (factura/boleta).</summary>
public record InvoiceIssued : IntegrationEvent
{
    public Guid InvoiceId { get; init; }
    public string Number { get; init; } = string.Empty;
    public string DocumentType { get; init; } = string.Empty; // Factura, Boleta
    public Guid? CustomerId { get; init; }
    public string? CustomerName { get; init; }
    /// <summary>Base imponible (neto sin impuestos).</summary>
    public decimal NetAmount { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal Total { get; init; }
    public string Currency { get; init; } = "PEN";
    public string TaxName { get; init; } = "IGV";
    /// <summary>Días de crédito para la CxC que genere Finanzas.</summary>
    public int CreditDays { get; init; } = 30;
    /// <summary>Líneas con producto (Logística las usa para descontar stock).</summary>
    public List<InvoiceIssuedLine> Lines { get; init; } = [];
    /// <summary>Comprobante origen cuando DocumentType es NotaCredito/NotaDebito.</summary>
    public Guid? ReferenceInvoiceId { get; init; }
}

public record InvoiceIssuedLine
{
    public Guid? ProductId { get; init; }
    public decimal Quantity { get; init; }
    public decimal UnitPrice { get; init; }
}

/// <summary>Un servicio somete una entidad a aprobación (workflow transversal).</summary>
public record ApprovalRequested : IntegrationEvent
{
    /// <summary>Servicio origen: "Logistics", "Sales"…</summary>
    public string SourceService { get; init; } = string.Empty;
    /// <summary>Tipo de entidad: "PurchaseOrder", "CreditNote"…</summary>
    public string EntityType { get; init; } = string.Empty;
    public Guid EntityId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "PEN";
    public string? RequestedBy { get; init; }
    public string? Description { get; init; }
}

/// <summary>Sistemas decidió una aprobación (o auto-aprobó por falta de regla).</summary>
public record ApprovalDecided : IntegrationEvent
{
    public string SourceService { get; init; } = string.Empty;
    public string EntityType { get; init; } = string.Empty;
    public Guid EntityId { get; init; }
    public bool Approved { get; init; }
    public string? DecidedBy { get; init; }
    public string? Comment { get; init; }
}

/// <summary>
/// Emisión automática del DbContext por cada alta/modificación/baja de
/// entidades de negocio. Sistemas la consume para la auditoría central.
/// </summary>
public record EntityChangedAudit : IntegrationEvent
{
    public string EntityName { get; init; } = string.Empty;
    public Guid EntityId { get; init; }
    public string Action { get; init; } = string.Empty; // Added, Modified, Deleted
    public string? ChangedBy { get; init; }
}
