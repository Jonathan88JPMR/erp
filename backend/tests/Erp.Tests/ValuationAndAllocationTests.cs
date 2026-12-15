using Erp.Infrastructure.Persistence;
using Erp.Services.Accounting.Infrastructure;
using Erp.Services.Finance.Domain;
using Erp.Services.Logistics.Application;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Erp.Tests;

public class ValuationAndAllocationTests
{
    private static CostingService Costing(LogisticsDbContext db, string method) =>
        new(db, new FakeCompanyParameters(),
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Logistics:CostingMethod"] = method
                })
                .Build());

    private static async Task<Warehouse> SeedWarehouse(LogisticsDbContext db)
    {
        var wh = new Warehouse { TenantId = TestIds.TenantId, Name = "Principal" };
        db.Warehouses.Add(wh);
        await db.SaveChangesAsync();
        return wh;
    }

    [Fact]
    public async Task Peps_consume_la_capa_mas_antigua_primero()
    {
        var db = TestDb.Create<LogisticsDbContext>();
        var wh = await SeedWarehouse(db);
        var productId = Guid.NewGuid();
        var costing = Costing(db, "PEPS");

        await costing.AddStockAsync(productId, wh.Id, 10, 10m, "OC-1", TestIds.TenantId);
        await costing.AddStockAsync(productId, wh.Id, 10, 20m, "OC-2", TestIds.TenantId);

        var cost = await costing.RemoveStockAsync(productId, wh.Id, 12, "V-1", TestIds.TenantId);
        await db.SaveChangesAsync();

        // 10 × 10 + 2 × 20 = 140
        Assert.Equal(140m, cost);
        var layers = await db.InventoryLayers.OrderBy(l => l.DateUtc).ToListAsync();
        Assert.Equal(0m, layers[0].RemainingQuantity);
        Assert.Equal(8m, layers[1].RemainingQuantity);
    }

    [Fact]
    public async Task Ueps_consume_la_capa_mas_reciente_primero()
    {
        var db = TestDb.Create<LogisticsDbContext>();
        var wh = await SeedWarehouse(db);
        var productId = Guid.NewGuid();
        var costing = Costing(db, "UEPS");

        await costing.AddStockAsync(productId, wh.Id, 10, 10m, "OC-1", TestIds.TenantId);
        await costing.AddStockAsync(productId, wh.Id, 10, 20m, "OC-2", TestIds.TenantId);

        var cost = await costing.RemoveStockAsync(productId, wh.Id, 12, "V-1", TestIds.TenantId);

        // 10 × 20 + 2 × 10 = 220
        Assert.Equal(220m, cost);
    }

    [Fact]
    public async Task Promedio_usa_costo_ponderado()
    {
        var db = TestDb.Create<LogisticsDbContext>();
        var wh = await SeedWarehouse(db);
        var productId = Guid.NewGuid();
        var costing = Costing(db, "Promedio");

        await costing.AddStockAsync(productId, wh.Id, 10, 10m, "OC-1", TestIds.TenantId);
        await costing.AddStockAsync(productId, wh.Id, 10, 20m, "OC-2", TestIds.TenantId);

        var stock = await db.StockItems.SingleAsync();
        Assert.Equal(15m, stock.UnitCost);

        var cost = await costing.RemoveStockAsync(productId, wh.Id, 4, "V-1", TestIds.TenantId);
        Assert.Equal(60m, cost);
    }

    [Fact]
    public async Task RemoveStock_sin_stock_lanza_excepcion()
    {
        var db = TestDb.Create<LogisticsDbContext>();
        var wh = await SeedWarehouse(db);
        var costing = Costing(db, "PEPS");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            costing.RemoveStockAsync(Guid.NewGuid(), wh.Id, 5, "V-1", TestIds.TenantId));
    }

    [Fact]
    public async Task PaymentReceived_con_ReceivableId_imputa_a_ese_documento()
    {
        var db = TestDb.Create<Services.Finance.Infrastructure.FinanceDbContext>();
        var newer = new Receivable
        {
            TenantId = TestIds.TenantId, Description = "F002", Amount = 500m,
            DueDate = DateTime.UtcNow.AddDays(60)
        };
        var older = new Receivable
        {
            TenantId = TestIds.TenantId, Description = "F001", Amount = 300m,
            DueDate = DateTime.UtcNow.AddDays(10)
        };
        db.Receivables.AddRange(older, newer);
        await db.SaveChangesAsync();

        var consumer = new Services.Finance.Application.PaymentReceivedConsumer(
            db, NullLogger<Services.Finance.Application.PaymentReceivedConsumer>.Instance);

        var paymentId = Guid.NewGuid();
        await consumer.Consume(Consume.Of(new PaymentReceived
        {
            TenantId = TestIds.TenantId,
            PaymentId = paymentId,
            Amount = 700m,
            ReceivableId = newer.Id
        }));

        // 500 va a la CxC indicada y el excedente (200) a la más antigua.
        Assert.Equal("Paid", newer.Status);
        Assert.Equal(200m, older.PaidAmount);
        var allocations = await db.PaymentAllocations.OrderBy(a => a.Amount).ToListAsync();
        Assert.Equal(2, allocations.Count);
        Assert.All(allocations, a => Assert.Equal(paymentId, a.PaymentId));
    }

    [Fact]
    public async Task PurchaseOrderReceived_crea_asiento_de_compra()
    {
        var db = TestDb.Create<AccountingDbContext>();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Accounting:PurchaseTaxRate"] = "0.18"
            })
            .Build();
        var consumer = new Services.Accounting.Application.PurchaseOrderReceivedConsumer(
            db, config, new SequenceGenerator<AccountingDbContext>(db),
            NullLogger<Services.Accounting.Application.PurchaseOrderReceivedConsumer>.Instance);

        var poId = Guid.NewGuid();
        await consumer.Consume(Consume.Of(new PurchaseOrderReceived
        {
            TenantId = TestIds.TenantId,
            PurchaseOrderId = poId,
            Number = "OC-000001",
            SupplierName = "Proveedor SA",
            TotalAmount = 1180m
        }));

        var entry = await db.JournalEntries.IgnoreQueryFilters().SingleAsync();
        Assert.Equal("Posted", entry.Status);
        Assert.Equal(1180m, entry.TotalCredit); // 42 proveedores
        Assert.Equal(1180m, entry.TotalDebit);  // 60 compras + 40 IGV
        Assert.Equal(1000m, entry.Lines.Single(l => l.AccountCode == "60").Debit);
        Assert.Equal(180m, entry.Lines.Single(l => l.AccountCode == "40").Debit);
    }

    [Fact]
    public async Task InvoiceIssued_publica_costo_de_ventas_valorizado()
    {
        var db = TestDb.Create<LogisticsDbContext>();
        var wh = await SeedWarehouse(db);
        var productId = Guid.NewGuid();
        var costing = Costing(db, "PEPS");
        await costing.AddStockAsync(productId, wh.Id, 10, 10m, "OC-1", TestIds.TenantId);
        await db.SaveChangesAsync();

        var bus = new Mock<IPublishEndpoint>();
        var consumer = LogisticsTestFactory.InvoiceConsumer(db, bus: bus.Object);

        var invoiceId = Guid.NewGuid();
        await consumer.Consume(Consume.Of(new InvoiceIssued
        {
            TenantId = TestIds.TenantId,
            InvoiceId = invoiceId,
            Number = "F001-00000009",
            Lines = [new InvoiceIssuedLine { ProductId = productId, Quantity = 3 }]
        }));

        bus.Verify(b => b.Publish(It.Is<CostOfGoodsSold>(c =>
                c.TotalCost == 30m && c.InvoiceId == invoiceId),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(7m, (await db.StockItems.SingleAsync()).Quantity);
    }

    [Fact]
    public async Task CostOfGoodsSold_crea_asiento_69_20()
    {
        var db = TestDb.Create<AccountingDbContext>();
        var consumer = new Services.Accounting.Application.CostOfGoodsSoldConsumer(
            db, new ConfigurationBuilder().Build(),
            new SequenceGenerator<AccountingDbContext>(db),
            NullLogger<Services.Accounting.Application.CostOfGoodsSoldConsumer>.Instance);

        await consumer.Consume(Consume.Of(new CostOfGoodsSold
        {
            TenantId = TestIds.TenantId,
            InvoiceId = Guid.NewGuid(),
            Number = "F001-00000009",
            TotalCost = 30m,
            CostingMethod = "PEPS"
        }));

        var entry = await db.JournalEntries.IgnoreQueryFilters().SingleAsync();
        Assert.Equal("69", entry.Lines.Single(l => l.Debit > 0).AccountCode);
        Assert.Equal("20", entry.Lines.Single(l => l.Credit > 0).AccountCode);
    }
}
