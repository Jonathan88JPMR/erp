using Erp.Infrastructure.Security;
using Erp.Services.Sales.Application;
using Erp.Services.Sales.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Sales.Controllers;

[ApiController]
[Route("api/einvoicing")]
public class EInvoicingController(SalesDbContext db, EInvoiceService service) : ControllerBase
{
    /// <summary>Todos los documentos electrónicos enviados (para la bandeja SUNAT).</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await db.ElectronicDocuments.Include(e => e.Invoice)
            .OrderByDescending(e => e.CreatedAtUtc)
            .Select(e => new
            {
                e.Id, e.InvoiceId,
                InvoiceNumber = e.Invoice != null ? e.Invoice.Number : "",
                DocumentType = e.Invoice != null ? e.Invoice.DocumentType : "",
                CustomerName = e.Invoice != null ? e.Invoice.CustomerName : "",
                e.Provider, e.Status, e.ResponseCode, e.ResponseDescription,
                e.Ticket, e.HashCode, e.SentAtUtc
            })
            .Take(100).ToListAsync(ct));

    /// <summary>Genera el UBL del comprobante y lo envía a SUNAT/OSE. Idempotente.</summary>
    [HttpPost("{invoiceId:guid}/send")]
    [RequirePermission("sales.invoices.issue")]
    public async Task<IActionResult> Send(Guid invoiceId, CancellationToken ct)
    {
        try
        {
            var doc = await service.SendAsync(invoiceId, ct);
            return Ok(new { doc.Id, doc.Status, doc.ResponseCode, doc.ResponseDescription, doc.Ticket, doc.HashCode, doc.SentAtUtc });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{invoiceId:guid}")]
    public async Task<IActionResult> GetStatus(Guid invoiceId, CancellationToken ct)
        => await db.ElectronicDocuments.FirstOrDefaultAsync(e => e.InvoiceId == invoiceId, ct) is { } d
            ? Ok(new { d.Id, d.InvoiceId, d.Provider, d.Status, d.ResponseCode, d.ResponseDescription, d.Ticket, d.HashCode, d.SentAtUtc })
            : NotFound();

    /// <summary>Descarga el XML UBL 2.1 generado para el comprobante.</summary>
    [HttpGet("{invoiceId:guid}/xml")]
    public async Task<IActionResult> GetXml(Guid invoiceId, CancellationToken ct)
        => await db.ElectronicDocuments.FirstOrDefaultAsync(e => e.InvoiceId == invoiceId, ct) is { } d
            ? Content(d.UblXml, "application/xml") : NotFound();
}
