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
/// Consume InvoiceIssued (Ventas) y asienta la venta:
/// Debe → cuentas por cobrar (total), Haber → ventas (neto) + impuesto por pagar.
/// Cuentas configurables: Accounting:ReceivableAccount / SalesAccount / TaxPayableAccount.
/// </summary>
public class InvoiceIssuedConsumer(
    AccountingDbContext db,
    IConfiguration configuration,
    ISequenceGenerator sequences,
    ILogger<InvoiceIssuedConsumer> logger) : IConsumer<InvoiceIssued>
{
    public async Task Consume(ConsumeContext<InvoiceIssued> context)
    {
        var msg = context.Message;
        var sourceKey = $"InvoiceIssued:{msg.InvoiceId}";

        if (await db.JournalEntries.IgnoreQueryFilters().AnyAsync(e => e.SourceEvent == sourceKey))
            return;

        var receivable = configuration["Accounting:ReceivableAccount"] ?? "121";
        var sales = configuration["Accounting:SalesAccount"] ?? "70";
        var taxPayable = configuration["Accounting:TaxPayableAccount"] ?? "40";
        var isCreditNote = msg.DocumentType == "NotaCredito";

        var lines = new List<JournalLine>
        {
            new()
            {
                AccountCode = receivable, AccountName = "Cuentas por Cobrar",
                Debit = isCreditNote ? 0 : msg.Total, Credit = isCreditNote ? msg.Total : 0,
                TenantId = msg.TenantId
            },
            new()
            {
                AccountCode = sales, AccountName = "Ventas",
                Debit = isCreditNote ? msg.NetAmount : 0, Credit = isCreditNote ? 0 : msg.NetAmount,
                TenantId = msg.TenantId
            }
        };
        if (msg.TaxAmount > 0)
            lines.Add(new JournalLine
            {
                AccountCode = taxPayable, AccountName = $"{msg.TaxName} por Pagar",
                Debit = isCreditNote ? msg.TaxAmount : 0,
                Credit = isCreditNote ? 0 : msg.TaxAmount,
                TenantId = msg.TenantId
            });

        var entry = new JournalEntry
        {
            TenantId = msg.TenantId,
            Number = await sequences.NextForTenantAsync(msg.TenantId, "JournalEntry", "JE", 6, context.CancellationToken),
            Description = $"Venta {msg.DocumentType} {msg.Number} - {msg.CustomerName ?? "cliente"}",
            SourceEvent = sourceKey,
            Lines = lines
        };

        entry.Post();
        db.JournalEntries.Add(entry);
        await db.SaveChangesAsync();

        logger.LogInformation("Asiento {Number} generado por {Source}", entry.Number, sourceKey);
    }
}
