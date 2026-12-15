using Erp.Infrastructure.Security;
using Erp.Infrastructure.Persistence;
using Erp.Services.Sales.Application;
using Erp.Services.Sales.Domain;
using Erp.Services.Sales.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Sales.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InvoicesController(SalesDbContext db, IConfiguration configuration, ISequenceGenerator sequences, EInvoiceService einvoice, EffectiveTaxEngine tax) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, [FromQuery] string? documentType, [FromQuery] Guid? branchId, CancellationToken ct)
    {
        var query = db.Invoices.Include(i => i.Lines).AsQueryable();
        if (!string.IsNullOrEmpty(status))
            query = query.Where(i => i.Status == status);
        if (!string.IsNullOrEmpty(documentType))
            query = query.Where(i => i.DocumentType == documentType);
        if (branchId.HasValue)
            query = query.Where(i => i.BranchId == branchId);
        return Ok(await query.OrderByDescending(i => i.CreatedAtUtc).Take(200).ToListAsync(ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await db.Invoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id, ct) is { } e
            ? Ok(e) : NotFound();

    /// <summary>Crea un comprobante directo en borrador (sin pedido previo).</summary>
    [HttpPost]
    [RequirePermission("sales.invoices.create")]
    public async Task<IActionResult> Create([FromBody] Invoice entity, CancellationToken ct)
    {
        var type = string.Equals(entity.DocumentType, "Boleta", StringComparison.OrdinalIgnoreCase)
            ? "Boleta" : "Factura";
        entity.DocumentType = type;
        entity.Series = type == "Boleta"
            ? configuration["Sales:TicketSeries"] ?? "B001"
            : configuration["Sales:InvoiceSeries"] ?? "F001";
        entity.TaxName = (await tax.ResolveAsync("GRAVADA", ct)).Name;

        foreach (var line in entity.Lines)
        {
            var (net, taxAmt, rule) = await tax.CalcLineAsync(line.TaxCode, line.Quantity, line.UnitPrice, ct);
            line.NetAmount = net;
            line.TaxAmount = taxAmt;
            line.TaxName = rule.Name;
            line.TaxRate = rule.Rate;
        }
        entity.Recalculate();

        db.Invoices.Add(entity);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }

    /// <summary>Emite el comprobante: le asigna número correlativo y publica InvoiceIssued.</summary>
    [HttpPost("{id:guid}/issue")]
    [RequirePermission("sales.invoices.issue")]
    public async Task<IActionResult> Issue(Guid id, CancellationToken ct)
    {
        var invoice = await db.Invoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id, ct);
        if (invoice is null) return NotFound();
        if (invoice.Status != "Draft")
            return BadRequest(new { error = $"El comprobante está en estado {invoice.Status}." });
        if (invoice.Lines.Count == 0 || invoice.Total <= 0)
            return BadRequest(new { error = "El comprobante no tiene líneas o total cero." });

        invoice.Number = await sequences.NextAsync("Invoice", invoice.Series, 8, ct);
        var result = invoice.Issue();
        if (result.IsFailure) return BadRequest(new { error = result.Error!.Message });

        await db.SaveChangesAsync(ct);

        if (string.Equals(configuration["Sunat:AutoSend"], "true", StringComparison.OrdinalIgnoreCase))
        {
            try { await einvoice.SendAsync(invoice.Id, ct); }
            catch { /* el envío manual por /api/einvoicing queda disponible */ }
        }
        return Ok(invoice);
    }

    /// <summary>
    /// Genera una Nota de Crédito en borrador a partir de un comprobante emitido
    /// (copia las líneas, referencia el origen). Luego se emite con /{id}/issue,
    /// lo que revierte CxC en Finanzas, el asiento en Contabilidad y devuelve stock.
    /// </summary>
    [HttpPost("{id:guid}/credit-note")]
    [RequirePermission("sales.invoices.issue")]
    public async Task<IActionResult> CreditNote(Guid id, [FromBody] CreditNoteRequest? request, CancellationToken ct)
    {
        var source = await db.Invoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id, ct);
        if (source is null) return NotFound();
        if (source.Status != "Issued")
            return BadRequest(new { error = "Solo se crea nota de crédito de un comprobante emitido." });
        if (source.DocumentType == "NotaCredito")
            return BadRequest(new { error = "No se puede emitir nota de crédito de otra nota de crédito." });

        var nc = new Invoice
        {
            DocumentType = "NotaCredito",
            Series = configuration["Sales:CreditNoteSeries"] ?? "FC01",
            CustomerId = source.CustomerId,
            CustomerName = source.CustomerName,
            CustomerTaxId = source.CustomerTaxId,
            Currency = source.Currency,
            CreditDays = 0,
            TaxName = source.TaxName,
            ReferenceInvoiceId = source.Id,
            ReferenceNumber = source.Number,
            ReferenceReason = request?.Reason ?? "Anulación de la operación",
            BranchId = source.BranchId,
            Lines = source.Lines.Select(l => new InvoiceLine
            {
                ProductId = l.ProductId,
                Description = l.Description,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                TaxCode = l.TaxCode,
                TaxName = l.TaxName,
                TaxRate = l.TaxRate,
                NetAmount = l.NetAmount,
                TaxAmount = l.TaxAmount
            }).ToList()
        };
        nc.Recalculate();

        db.Invoices.Add(nc);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = nc.Id }, nc);
    }

    public record CreditNoteRequest(string? Reason);

    [HttpPost("{id:guid}/void")]
    [RequirePermission("sales.invoices.void")]
    public async Task<IActionResult> Void(Guid id, CancellationToken ct)
    {
        var invoice = await db.Invoices.FirstOrDefaultAsync(i => i.Id == id, ct);
        if (invoice is null) return NotFound();
        var result = invoice.Void();
        if (result.IsFailure) return BadRequest(new { error = result.Error!.Message });
        await db.SaveChangesAsync(ct);
        return Ok(invoice);
    }

    /// <summary>Reglas de impuestos configuradas (para armar líneas en el frontend).</summary>
    [HttpGet("~/api/sales/taxes")]
    public async Task<IActionResult> GetTaxes(CancellationToken ct) => Ok(await tax.GetRulesAsync(ct));
}
