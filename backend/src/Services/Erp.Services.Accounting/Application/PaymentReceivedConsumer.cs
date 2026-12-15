using Erp.Services.Accounting.Domain;
using Erp.Services.Accounting.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Erp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Erp.Services.Accounting.Application;

/// <summary>
/// Consume PaymentReceived (Tesorería) y genera el asiento contable automático:
/// Debe → cuenta de caja/banco, Haber → cuenta por cobrar.
/// </summary>
public class PaymentReceivedConsumer(
    AccountingDbContext db,
    IConfiguration configuration,
    ISequenceGenerator sequences,
    ILogger<PaymentReceivedConsumer> logger) : IConsumer<PaymentReceived>
{
    public async Task Consume(ConsumeContext<PaymentReceived> context)
    {
        var msg = context.Message;
        var sourceKey = $"PaymentReceived:{msg.PaymentId}";

        // Idempotencia: no duplicar el asiento si el evento se reintenta.
        if (await db.JournalEntries.IgnoreQueryFilters()
            .AnyAsync(e => e.SourceEvent == sourceKey))
        {
            logger.LogInformation("Asiento para {Source} ya existe, se omite", sourceKey);
            return;
        }

        var cashAccount = configuration["Accounting:CashAccount"] ?? "101";
        var receivableAccount = configuration["Accounting:ReceivableAccount"] ?? "121";

        var entry = new JournalEntry
        {
            TenantId = msg.TenantId,
            Number = await sequences.NextForTenantAsync(msg.TenantId, "JournalEntry", "JE", 6, context.CancellationToken),
            Description = $"Cobro {msg.Reference} - {msg.CustomerName ?? "cliente"}",
            SourceEvent = sourceKey,
            Lines =
            [
                new JournalLine
                {
                    AccountCode = cashAccount,
                    AccountName = "Caja y Bancos",
                    Debit = msg.Amount,
                    TenantId = msg.TenantId
                },
                new JournalLine
                {
                    AccountCode = receivableAccount,
                    AccountName = "Cuentas por Cobrar",
                    Credit = msg.Amount,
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
