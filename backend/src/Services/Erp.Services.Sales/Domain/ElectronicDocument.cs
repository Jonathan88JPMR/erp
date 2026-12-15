using Erp.SharedKernel.Domain;

namespace Erp.Services.Sales.Domain;

/// <summary>Registro del envío electrónico de un comprobante a SUNAT/OSE (XML UBL + respuesta CDR).</summary>
public class ElectronicDocument : TenantEntity
{
    public Guid InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public string Provider { get; set; } = string.Empty;
    /// <summary>XML UBL 2.1 generado (firmado cuando hay certificado configurado).</summary>
    public string UblXml { get; set; } = string.Empty;
    public string HashCode { get; set; } = string.Empty;
    /// <summary>Pending | Sent | Accepted | Rejected | Error</summary>
    public string Status { get; set; } = "Pending";
    public string ResponseCode { get; set; } = string.Empty;
    public string ResponseDescription { get; set; } = string.Empty;
    public string? Ticket { get; set; }
    public DateTime? SentAtUtc { get; set; }
}
