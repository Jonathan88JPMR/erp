using Erp.Services.Sales.Domain;
using Erp.Services.Sales.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Sales.Application;

/// <summary>Orquesta la emisión electrónica: UBL → proveedor → ElectronicDocument + estado en la factura.</summary>
public class EInvoiceService(SalesDbContext db, IEInvoiceProvider provider, IConfiguration configuration,
    Erp.Infrastructure.Tenancy.ICompanyParameters companyParameters)
{
    public async Task<ElectronicDocument> SendAsync(Guid invoiceId, CancellationToken ct)
    {
        var invoice = await db.Invoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == invoiceId, ct)
            ?? throw new InvalidOperationException("Comprobante no encontrado.");
        if (invoice.Status != "Issued")
            throw new InvalidOperationException("Solo se envía a SUNAT un comprobante emitido.");

        var existing = await db.ElectronicDocuments.FirstOrDefaultAsync(e => e.InvoiceId == invoiceId, ct);
        if (existing is { Status: "Accepted" })
            return existing; // idempotente: ya está en SUNAT

        // Credenciales SUNAT por empresa (Company.Parameters en Tenant) con
        // fallback a la configuración global del servicio.
        var ruc = await companyParameters.GetStringAsync("sunatRuc", ct)
            ?? configuration["Sunat:Ruc"] ?? string.Empty;
        var name = await companyParameters.GetStringAsync("sunatBusinessName", ct)
            ?? configuration["Sunat:BusinessName"] ?? "Empresa";
        var xml = UblInvoiceBuilder.Build(invoice, ruc, name);

        // Firma digital del XML si hay certificado .pfx configurado (producción).
        var certificate = XmlSigner.LoadCertificate(configuration);
        if (certificate is not null)
            xml = XmlSigner.Sign(xml, certificate, "#SignatureSP");

        var result = await provider.SendAsync(invoice, xml, ct);

        var doc = existing ?? new ElectronicDocument { InvoiceId = invoiceId };
        doc.Provider = provider.Name;
        doc.UblXml = xml;
        doc.HashCode = UblInvoiceBuilder.ComputeHash(xml);
        doc.Status = result.Status;
        doc.ResponseCode = result.ResponseCode;
        doc.ResponseDescription = result.Description;
        doc.Ticket = result.Ticket;
        doc.SentAtUtc = DateTime.UtcNow;

        invoice.SunatStatus = result.Status;

        if (existing is null) db.ElectronicDocuments.Add(doc);
        await db.SaveChangesAsync(ct);
        return doc;
    }
}
