using Erp.Infrastructure.Persistence;
using Erp.Services.Accounting.Domain;
using Erp.Services.Accounting.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Erp.Services.Accounting.Application;

/// <summary>
/// Consume PurchaseOrderReceived (Logística) y asienta la compra:
/// Debe → compras (+ crédito fiscal si Accounting:PurchaseTaxRate &gt; 0),
/// Haber → cuentas por pagar comerciales.
/// Cuentas: Accounting:PurchasesAccount / TaxCreditAccount / PayableAccount.
/// </summary>
public class PurchaseOrderReceivedConsumer(
    AccountingDbContext db,
    IConfiguration configuration,
    ISequenceGenerator sequences,
    ILogger<PurchaseOrderReceivedConsumer> logger) : IConsumer<PurchaseOrderReceived>
{
    public async Task Consume(ConsumeContext<PurchaseOrderReceived> context)
    {
        var msg = context.Message;
        var sourceKey = $"PurchaseOrderReceived:{msg.PurchaseOrderId}";

        if (await db.JournalEntries.IgnoreQueryFilters().AnyAsync(e => e.SourceEvent == sourceKey))
            return;

        var purchases = configuration["Accounting:PurchasesAccount"] ?? "60";
        var taxCredit = configuration["Accounting:TaxCreditAccount"] ?? "40";
        var payable = configuration["Accounting:PayableAccount"] ?? "42";
        var taxRate = decimal.TryParse(configuration["Accounting:PurchaseTaxRate"], out var r) ? r : 0m;

        var net = taxRate > 0 ? Math.Round(msg.TotalAmount / (1 + taxRate), 2) : msg.TotalAmount;
        var tax = msg.TotalAmount - net;

        var lines = new List<JournalLine>
        {
            new()
            {
                AccountCode = purchases, AccountName = "Compras",
                Debit = net, TenantId = msg.TenantId
            }
        };
        if (tax > 0)
            lines.Add(new JournalLine
            {
                AccountCode = taxCredit, AccountName = "Crédito Fiscal",
                Debit = tax, TenantId = msg.TenantId
            });
        lines.Add(new JournalLine
        {
            AccountCode = payable, AccountName = "Cuentas por Pagar",
            Credit = msg.TotalAmount, TenantId = msg.TenantId
        });

        var entry = new JournalEntry
        {
            TenantId = msg.TenantId,
            Number = await sequences.NextForTenantAsync(msg.TenantId, "JournalEntry", "JE", 6, context.CancellationToken),
            Description = $"Compra {msg.Number} - {msg.SupplierName ?? "proveedor"}",
            SourceEvent = sourceKey,
            Lines = lines
        };

        entry.Post();
        db.JournalEntries.Add(entry);
        await db.SaveChangesAsync();

        logger.LogInformation("Asiento {Number} generado por {Source}", entry.Number, sourceKey);
    }
}

/// <summary>
/// Consume CostOfGoodsSold (Logística): asienta el costo de la mercadería
/// vendida según el método de valorización usado en la salida de stock.
/// Debe → costo de ventas, Haber → mercaderías (en NC se invierte).
/// Cuentas: Accounting:CogsAccount / InventoryAccount.
/// </summary>
public class CostOfGoodsSoldConsumer(
    AccountingDbContext db,
    IConfiguration configuration,
    ISequenceGenerator sequences,
    ILogger<CostOfGoodsSoldConsumer> logger) : IConsumer<CostOfGoodsSold>
{
    public async Task Consume(ConsumeContext<CostOfGoodsSold> context)
    {
        var msg = context.Message;
        var sourceKey = $"CostOfGoodsSold:{msg.InvoiceId}";

        if (await db.JournalEntries.IgnoreQueryFilters().AnyAsync(e => e.SourceEvent == sourceKey))
            return;

        var cogs = configuration["Accounting:CogsAccount"] ?? "69";
        var inventory = configuration["Accounting:InventoryAccount"] ?? "20";
        var cost = Math.Abs(msg.TotalCost);
        var isReturn = msg.TotalCost < 0;

        var entry = new JournalEntry
        {
            TenantId = msg.TenantId,
            Number = await sequences.NextForTenantAsync(msg.TenantId, "JournalEntry", "JE", 6, context.CancellationToken),
            Description = $"Costo de ventas {msg.Number} ({msg.CostingMethod})",
            SourceEvent = sourceKey,
            Lines =
            [
                new JournalLine
                {
                    AccountCode = cogs, AccountName = "Costo de Ventas",
                    Debit = isReturn ? 0 : cost, Credit = isReturn ? cost : 0,
                    TenantId = msg.TenantId
                },
                new JournalLine
                {
                    AccountCode = inventory, AccountName = "Mercaderías",
                    Debit = isReturn ? cost : 0, Credit = isReturn ? 0 : cost,
                    TenantId = msg.TenantId
                }
            ]
        };

        entry.Post();
        db.JournalEntries.Add(entry);
        await db.SaveChangesAsync();

        logger.LogInformation("Asiento {Number} generado por {Source}", entry.Number, sourceKey);
    }
}
