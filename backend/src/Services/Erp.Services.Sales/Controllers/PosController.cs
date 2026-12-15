using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Security;
using Erp.Services.Sales.Application;
using Erp.Services.Sales.Domain;
using Erp.Services.Sales.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Sales.Controllers;

/// <summary>Punto de venta: crea y emite el comprobante en una sola operación.</summary>
[ApiController]
[Route("api/[controller]")]
public class PosController(SalesDbContext db, IConfiguration configuration, ISequenceGenerator sequences, EffectiveTaxEngine tax) : ControllerBase
{
    public record CheckoutLine(Guid? ProductId, string Description, decimal Quantity,
        decimal UnitPrice, string? TaxCode);
    public record CheckoutRequest(string CustomerName, string? DocumentType,
        string? Currency, List<CheckoutLine> Lines);

    /// <summary>
    /// Venta rápida POS: crea el comprobante, le asigna número y lo emite
    /// (InvoiceIssued → CxC + asiento + descuento de stock vía eventos).
    /// </summary>
    [HttpPost("checkout")]
    [RequirePermission("sales.pos.checkout")]
    public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request, CancellationToken ct)
    {
        if (request.Lines.Count == 0)
            return BadRequest(new { error = "La venta no tiene líneas." });

        var type = string.Equals(request.DocumentType, "Factura", StringComparison.OrdinalIgnoreCase)
            ? "Factura" : "Boleta";
        var series = type == "Boleta"
            ? configuration["Sales:TicketSeries"] ?? "B001"
            : configuration["Sales:InvoiceSeries"] ?? "F001";

        var rules = await tax.GetRulesAsync(ct);
        var invoice = new Invoice
        {
            DocumentType = type,
            Series = series,
            CustomerName = string.IsNullOrWhiteSpace(request.CustomerName) ? "Público General" : request.CustomerName,
            Currency = request.Currency ?? configuration["Sales:DefaultCurrency"] ?? "PEN",
            CreditDays = 0,
            TaxName = rules.First(r => r.Code == "GRAVADA").Name,
            Lines = request.Lines.Select(l =>
            {
                var rule = rules.FirstOrDefault(r => r.Code.Equals(l.TaxCode ?? "GRAVADA", StringComparison.OrdinalIgnoreCase)) ?? rules[0];
                var net = Math.Round(l.Quantity * l.UnitPrice, 2);
                return new InvoiceLine
                {
                    ProductId = l.ProductId,
                    Description = l.Description,
                    Quantity = l.Quantity,
                    UnitPrice = l.UnitPrice,
                    TaxCode = rule.Code,
                    TaxName = rule.Name,
                    TaxRate = rule.Rate,
                    NetAmount = net,
                    TaxAmount = Math.Round(net * rule.Rate, 2)
                };
            }).ToList()
        };
        invoice.Recalculate();

        invoice.Number = await sequences.NextAsync("Invoice", series, 8, ct);
        var result = invoice.Issue();
        if (result.IsFailure) return BadRequest(new { error = result.Error!.Message });

        db.Invoices.Add(invoice);
        await db.SaveChangesAsync(ct);
        return Ok(invoice);
    }
}
