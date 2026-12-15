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
public class QuotesController(SalesDbContext db, IConfiguration configuration, ISequenceGenerator sequences, EffectiveTaxEngine tax) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, CancellationToken ct)
    {
        var query = db.Quotes.Include(q => q.Lines).AsQueryable();
        if (!string.IsNullOrEmpty(status))
            query = query.Where(q => q.Status == status);
        return Ok(await query.OrderByDescending(q => q.CreatedAtUtc).Take(200).ToListAsync(ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await db.Quotes.Include(q => q.Lines).FirstOrDefaultAsync(q => q.Id == id, ct) is { } e
            ? Ok(e) : NotFound();

    [HttpPost]
    [RequirePermission("sales.quotes.create")]
    public async Task<IActionResult> Create([FromBody] Quote entity, CancellationToken ct)
    {
        var series = configuration["Sales:QuoteSeries"] ?? "COT";
        entity.Number = await sequences.NextAsync("Quote", series, 6, ct);
        entity.ValidUntil = entity.ValidUntil == default ? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15)) : entity.ValidUntil;
        await ApplyTaxes(entity.Lines, ct);
        entity.Recalculate();

        db.Quotes.Add(entity);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }

    [HttpPost("{id:guid}/send")]
    [RequirePermission("sales.quotes.send")]
    public async Task<IActionResult> Send(Guid id, CancellationToken ct)
        => await Transition(id, q => q.Send(), ct);

    [HttpPost("{id:guid}/accept")]
    [RequirePermission("sales.quotes.accept")]
    public async Task<IActionResult> Accept(Guid id, CancellationToken ct)
        => await Transition(id, q => q.Accept(), ct);

    [HttpPost("{id:guid}/reject")]
    [RequirePermission("sales.quotes.reject")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken ct)
        => await Transition(id, q => q.Reject(), ct);

    /// <summary>Convierte la cotización aceptada en pedido de venta.</summary>
    [HttpPost("{id:guid}/convert")]
    [RequirePermission("sales.orders.create")]
    public async Task<IActionResult> ConvertToOrder(Guid id, CancellationToken ct)
    {
        var quote = await db.Quotes.Include(q => q.Lines).FirstOrDefaultAsync(q => q.Id == id, ct);
        if (quote is null) return NotFound();
        if (quote.Status != "Accepted")
            return BadRequest(new { error = "Solo se convierte una cotización aceptada." });
        if (await db.SalesOrders.AnyAsync(o => o.QuoteId == id, ct))
            return Conflict(new { error = "La cotización ya fue convertida a pedido." });

        var order = new SalesOrder
        {
            QuoteId = quote.Id,
            CustomerId = quote.CustomerId,
            CustomerName = quote.CustomerName,
            Currency = quote.Currency,
            Number = await sequences.NextAsync("SalesOrder", configuration["Sales:OrderSeries"] ?? "OV", 6, ct),
            Lines = quote.Lines.Select(l => new SalesOrderLine
            {
                ProductId = l.ProductId,
                Description = l.Description,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                TaxCode = l.TaxCode,
                NetAmount = l.NetAmount,
                TaxAmount = l.TaxAmount
            }).ToList()
        };
        order.Recalculate();
        db.SalesOrders.Add(order);
        await db.SaveChangesAsync(ct);
        return Ok(order);
    }

    private async Task ApplyTaxes(IEnumerable<QuoteLine> lines, CancellationToken ct)
    {
        foreach (var line in lines)
        {
            var (net, taxAmt, _) = await tax.CalcLineAsync(line.TaxCode, line.Quantity, line.UnitPrice, ct);
            line.NetAmount = net;
            line.TaxAmount = taxAmt;
        }
    }

    private async Task<IActionResult> Transition(Guid id, Func<Quote, SharedKernel.Domain.Result> action, CancellationToken ct)
    {
        var quote = await db.Quotes.FirstOrDefaultAsync(q => q.Id == id, ct);
        if (quote is null) return NotFound();
        var result = action(quote);
        if (result.IsFailure) return BadRequest(new { error = result.Error!.Message });
        await db.SaveChangesAsync(ct);
        return Ok(quote);
    }
}
