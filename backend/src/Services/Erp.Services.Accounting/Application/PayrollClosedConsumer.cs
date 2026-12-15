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
/// Consume EmployeePayrollClosed (RRHH) y genera la provisión:
/// Debe → gasto por remuneraciones, Haber → remuneraciones por pagar.
/// </summary>
public class PayrollClosedConsumer(
    AccountingDbContext db,
    IConfiguration configuration,
    ISequenceGenerator sequences,
    ILogger<PayrollClosedConsumer> logger) : IConsumer<EmployeePayrollClosed>
{
    public async Task Consume(ConsumeContext<EmployeePayrollClosed> context)
    {
        var msg = context.Message;
        var sourceKey = $"EmployeePayrollClosed:{msg.PayrollId}";

        if (await db.JournalEntries.IgnoreQueryFilters()
            .AnyAsync(e => e.SourceEvent == sourceKey))
            return;

        var expenseAccount = configuration["Accounting:PayrollExpenseAccount"] ?? "62";
        var payableAccount = configuration["Accounting:PayrollPayableAccount"] ?? "41";

        var entry = new JournalEntry
        {
            TenantId = msg.TenantId,
            Number = await sequences.NextForTenantAsync(msg.TenantId, "JournalEntry", "JE", 6, context.CancellationToken),
            Description = $"Provisión planilla {msg.Period}",
            SourceEvent = sourceKey,
            Lines =
            [
                new JournalLine
                {
                    AccountCode = expenseAccount,
                    AccountName = "Gastos de Personal",
                    Debit = msg.GrossAmount,
                    TenantId = msg.TenantId
                },
                new JournalLine
                {
                    AccountCode = payableAccount,
                    AccountName = "Remuneraciones por Pagar",
                    Credit = msg.GrossAmount,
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
