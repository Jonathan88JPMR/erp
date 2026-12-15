using Xunit;
using Erp.Services.Finance.Application;
using Erp.Services.Finance.Domain;
using Erp.Services.Finance.Infrastructure;
using Erp.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erp.Tests;

public class FinanceConsumersTests
{
    [Fact]
    public async Task OpportunityWon_crea_cuenta_por_cobrar()
    {
        var db = TestDb.Create<FinanceDbContext>();
        var consumer = new OpportunityWonConsumer(
            db, NullLogger<OpportunityWonConsumer>.Instance);

        var opportunityId = Guid.NewGuid();
        await consumer.Consume(Consume.Of(new OpportunityWon
        {
            TenantId = TestIds.TenantId,
            OpportunityId = opportunityId,
            CustomerId = Guid.NewGuid(),
            CustomerName = "Inversiones Roca",
            Title = "Venta Lote 12",
            Amount = 48000m
        }));

        var cx = await db.Receivables.IgnoreQueryFilters().SingleAsync();
        Assert.Equal("Pending", cx.Status);
        Assert.Equal(48000m, cx.Amount);
        Assert.Equal($"OpportunityWon:{opportunityId}", cx.SourceEvent);
    }

    [Fact]
    public async Task OpportunityWon_es_idempotente()
    {
        var db = TestDb.Create<FinanceDbContext>();
        var consumer = new OpportunityWonConsumer(
            db, NullLogger<OpportunityWonConsumer>.Instance);

        var evt = new OpportunityWon { TenantId = TestIds.TenantId, OpportunityId = Guid.NewGuid(), Amount = 10m };
        await consumer.Consume(Consume.Of(evt));
        await consumer.Consume(Consume.Of(evt));

        Assert.Equal(1, await db.Receivables.IgnoreQueryFilters().CountAsync());
    }

    [Fact]
    public async Task PurchaseOrderReceived_crea_cuenta_por_pagar()
    {
        var db = TestDb.Create<FinanceDbContext>();
        var consumer = new PurchaseOrderReceivedConsumer(
            db, NullLogger<PurchaseOrderReceivedConsumer>.Instance);

        var poId = Guid.NewGuid();
        await consumer.Consume(Consume.Of(new PurchaseOrderReceived
        {
            TenantId = TestIds.TenantId,
            PurchaseOrderId = poId,
            Number = "OC-0007",
            SupplierName = "Aceros SA",
            TotalAmount = 9300m
        }));

        var cp = await db.Payables.IgnoreQueryFilters().SingleAsync();
        Assert.Equal($"PurchaseOrderReceived:{poId}", cp.SourceEvent);
        Assert.Equal(9300m, cp.Amount);
    }

    [Fact]
    public async Task PaymentReceived_aplica_pago_a_la_cxc_mas_antigua()
    {
        var db = TestDb.Create<FinanceDbContext>();
        db.Receivables.Add(new Receivable
        {
            TenantId = TestIds.TenantId,
            Description = "CxC antigua",
            Amount = 1000m,
            DueDate = DateTime.UtcNow.AddDays(-10)
        });
        await db.SaveChangesAsync();

        var consumer = new Services.Finance.Application.PaymentReceivedConsumer(
            db, NullLogger<Services.Finance.Application.PaymentReceivedConsumer>.Instance);

        // Pago parcial → Partial
        await consumer.Consume(Consume.Of(new PaymentReceived
        {
            TenantId = TestIds.TenantId, PaymentId = Guid.NewGuid(), Amount = 400m
        }));
        var cx = await db.Receivables.IgnoreQueryFilters().SingleAsync();
        Assert.Equal("Partial", cx.Status);
        Assert.Equal(400m, cx.PaidAmount);

        // Completa el saldo → Paid
        await consumer.Consume(Consume.Of(new PaymentReceived
        {
            TenantId = TestIds.TenantId, PaymentId = Guid.NewGuid(), Amount = 600m
        }));
        Assert.Equal("Paid", cx.Status);
    }

    [Fact]
    public async Task PaymentReceived_sin_cxc_pendiente_no_falla()
    {
        var db = TestDb.Create<FinanceDbContext>();
        var consumer = new Services.Finance.Application.PaymentReceivedConsumer(
            db, NullLogger<Services.Finance.Application.PaymentReceivedConsumer>.Instance);

        await consumer.Consume(Consume.Of(new PaymentReceived
        {
            TenantId = TestIds.TenantId, PaymentId = Guid.NewGuid(), Amount = 100m
        }));

        Assert.Equal(0, await db.Receivables.IgnoreQueryFilters().CountAsync());
    }
}
