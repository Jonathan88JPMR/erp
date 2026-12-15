using Erp.Services.Finance.Domain;
using Erp.Services.Finance.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Erp.Services.Finance.Application;

/// <summary>Venta ganada en CRM → crea la cuenta por cobrar (vencimiento a 30 días).</summary>
public class OpportunityWonConsumer(
    FinanceDbContext db,
    ILogger<OpportunityWonConsumer> logger) : IConsumer<OpportunityWon>
{
    public async Task Consume(ConsumeContext<OpportunityWon> context)
    {
        var msg = context.Message;
        var sourceKey = $"OpportunityWon:{msg.OpportunityId}";

        if (await db.Receivables.IgnoreQueryFilters().AnyAsync(r => r.SourceEvent == sourceKey))
            return;

        db.Receivables.Add(new Receivable
        {
            TenantId = msg.TenantId,
            Description = $"Venta: {msg.Title}",
            CustomerId = msg.CustomerId,
            CustomerName = msg.CustomerName,
            Amount = msg.Amount,
            Currency = msg.Currency,
            DueDate = DateTime.UtcNow.AddDays(30),
            SourceEvent = sourceKey
        });
        await db.SaveChangesAsync();

        logger.LogInformation("CxC creada por {Source}", sourceKey);
    }
}

/// <summary>Orden de compra recibida en Logística → crea la cuenta por pagar.</summary>
public class PurchaseOrderReceivedConsumer(
    FinanceDbContext db,
    ILogger<PurchaseOrderReceivedConsumer> logger) : IConsumer<PurchaseOrderReceived>
{
    public async Task Consume(ConsumeContext<PurchaseOrderReceived> context)
    {
        var msg = context.Message;
        var sourceKey = $"PurchaseOrderReceived:{msg.PurchaseOrderId}";

        if (await db.Payables.IgnoreQueryFilters().AnyAsync(p => p.SourceEvent == sourceKey))
            return;

        db.Payables.Add(new Payable
        {
            TenantId = msg.TenantId,
            Description = $"Orden de compra {msg.Number}",
            SupplierName = msg.SupplierName,
            Amount = msg.TotalAmount,
            Currency = msg.Currency,
            DueDate = DateTime.UtcNow.AddDays(30),
            SourceEvent = sourceKey
        });
        await db.SaveChangesAsync();

        logger.LogInformation("CxP creada por {Source}", sourceKey);
    }
}

/// <summary>Cobro en Tesorería → lo aplica a la CxC más antigua pendiente.</summary>
public class PaymentReceivedConsumer(
    FinanceDbContext db,
    ILogger<PaymentReceivedConsumer> logger) : IConsumer<PaymentReceived>
{
    public async Task Consume(ConsumeContext<PaymentReceived> context)
    {
        var msg = context.Message;

        var receivable = await db.Receivables.IgnoreQueryFilters()
            .Where(r => r.TenantId == msg.TenantId && r.Status != "Paid")
            .OrderBy(r => r.DueDate)
            .FirstOrDefaultAsync();

        if (receivable is null)
        {
            logger.LogInformation("Pago {PaymentId} sin CxC pendiente en tenant {Tenant}",
                msg.PaymentId, msg.TenantId);
            return;
        }

        receivable.ApplyPayment(msg.Amount);
        await db.SaveChangesAsync();

        logger.LogInformation("Pago {PaymentId} aplicado a CxC {ReceivableId} ({Status})",
            msg.PaymentId, receivable.Id, receivable.Status);
    }
}

/// <summary>Comprobante emitido en Ventas → crea la cuenta por cobrar por el total.</summary>
public class InvoiceIssuedConsumer(
    FinanceDbContext db,
    ILogger<InvoiceIssuedConsumer> logger) : IConsumer<InvoiceIssued>
{
    public async Task Consume(ConsumeContext<InvoiceIssued> context)
    {
        var msg = context.Message;
        var sourceKey = $"InvoiceIssued:{msg.InvoiceId}";

        if (await db.Receivables.IgnoreQueryFilters().AnyAsync(r => r.SourceEvent == sourceKey))
            return;

        if (msg.DocumentType == "NotaCredito")
        {
            // Crédito sobre la CxC del comprobante referenciado + memo de crédito negativo.
            if (msg.ReferenceInvoiceId is { } refId)
            {
                var original = await db.Receivables.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(r => r.TenantId == msg.TenantId
                        && r.SourceEvent == $"InvoiceIssued:{refId}");
                original?.ApplyCredit(msg.Total);
            }

            db.Receivables.Add(new Receivable
            {
                TenantId = msg.TenantId,
                Description = $"NC {msg.Number} (ref. {msg.ReferenceInvoiceId})",
                CustomerId = msg.CustomerId,
                CustomerName = msg.CustomerName,
                Amount = -msg.Total,
                Currency = msg.Currency,
                DueDate = DateTime.UtcNow,
                SourceEvent = sourceKey
            });
            await db.SaveChangesAsync();
            logger.LogInformation("NC {Number} aplicada a CxC ({Total} {Currency})",
                msg.Number, msg.Total, msg.Currency);
            return;
        }

        db.Receivables.Add(new Receivable
        {
            TenantId = msg.TenantId,
            Description = $"{msg.DocumentType} {msg.Number}",
            CustomerId = msg.CustomerId,
            CustomerName = msg.CustomerName,
            Amount = msg.Total,
            Currency = msg.Currency,
            DueDate = DateTime.UtcNow.AddDays(msg.CreditDays),
            SourceEvent = sourceKey
        });
        await db.SaveChangesAsync();

        logger.LogInformation("CxC creada por {Source} ({Total} {Currency})",
            sourceKey, msg.Total, msg.Currency);
    }
}
