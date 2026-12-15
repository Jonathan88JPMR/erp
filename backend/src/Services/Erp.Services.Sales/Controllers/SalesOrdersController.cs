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
public class SalesOrdersController(SalesDbContext db, IConfiguration configuration, ISequenceGenerator sequences, EffectiveTaxEngine tax) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, [FromQuery] Guid? branchId, CancellationToken ct)
    {
        var query = db.SalesOrders.Include(o => o.Lines).AsQueryable();
        if (!string.IsNullOrEmpty(status))
            query = query.Where(o => o.Status == status);
        if (branchId.HasValue)
            query = query.Where(o => o.BranchId == branchId);
        return Ok(await query.OrderByDescending(o => o.CreatedAtUtc).Take(200).ToListAsync(ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await db.SalesOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id, ct) is { } e
            ? Ok(e) : NotFound();

    [HttpPost]
    [RequirePermission("sales.orders.create")]
    public async Task<IActionResult> Create([FromBody] SalesOrder entity, CancellationToken ct)
    {
        entity.Number = await sequences.NextAsync("SalesOrder", configuration["Sales:OrderSeries"] ?? "OV", 6, ct);
        foreach (var line in entity.Lines)
        {
            var (net, taxAmt, _) = await tax.CalcLineAsync(line.TaxCode, line.Quantity, line.UnitPrice, ct);
            line.NetAmount = net;
            line.TaxAmount = taxAmt;
        }
        entity.Recalculate();

        db.SalesOrders.Add(entity);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }

    [HttpPost("{id:guid}/confirm")]
    [RequirePermission("sales.orders.confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct)
        => await Transition(id, o => o.Confirm(), ct);

    [HttpPost("{id:guid}/cancel")]
    [RequirePermission("sales.orders.cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
        => await Transition(id, o => o.Cancel(), ct);

    /// <summary>Genera la factura/boleta en borrador a partir del pedido confirmado.</summary>
    [HttpPost("{id:guid}/invoice")]
    [RequirePermission("sales.invoices.create")]
    public async Task<IActionResult> InvoiceOrder(Guid id, [FromQuery] string documentType, CancellationToken ct)
    {
        var order = await db.SalesOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null) return NotFound();
        if (order.Status != "Confirmed")
            return BadRequest(new { error = "Solo se factura un pedido confirmado." });
        if (await db.Invoices.AnyAsync(i => i.SalesOrderId == id, ct))
            return Conflict(new { error = "El pedido ya tiene un comprobante." });

        var type = string.Equals(documentType, "Boleta", StringComparison.OrdinalIgnoreCase)
            ? "Boleta" : "Factura";
        var series = type == "Boleta"
            ? configuration["Sales:TicketSeries"] ?? "B001"
            : configuration["Sales:InvoiceSeries"] ?? "F001";

        var rules = await tax.GetRulesAsync(ct);
        var invoice = new Invoice
        {
            DocumentType = type,
            Series = series,
            SalesOrderId = order.Id,
            CustomerId = order.CustomerId,
            CustomerName = order.CustomerName,
            Currency = order.Currency,
            CreditDays = order.CreditDays,
            TaxName = rules.First(r => r.Code == "GRAVADA").Name,
            Lines = order.Lines.Select(l =>
            {
                var rule = rules.FirstOrDefault(r => r.Code.Equals(l.TaxCode, StringComparison.OrdinalIgnoreCase)) ?? rules[0];
                return new InvoiceLine
                {
                    ProductId = l.ProductId,
                    Description = l.Description,
                    Quantity = l.Quantity,
                    UnitPrice = l.UnitPrice,
                    TaxCode = l.TaxCode,
                    TaxName = rule.Name,
                    TaxRate = rule.Rate,
                    NetAmount = l.NetAmount,
                    TaxAmount = l.TaxAmount
                };
            }).ToList()
        };
        invoice.Recalculate();

        order.MarkInvoiced();
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync(ct);
        return Ok(invoice);
    }

    private async Task<IActionResult> Transition(Guid id, Func<SalesOrder, SharedKernel.Domain.Result> action, CancellationToken ct)
    {
        var order = await db.SalesOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null) return NotFound();
        var result = action(order);
        if (result.IsFailure) return BadRequest(new { error = result.Error!.Message });
        await db.SaveChangesAsync(ct);
        return Ok(order);
    }
}
