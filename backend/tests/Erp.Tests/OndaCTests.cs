using Erp.Services.CRM.Domain;
using Erp.Services.Finance.Domain;
using Erp.Services.Logistics.Application;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Erp.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Erp.Tests;

public class RentalTests
{
    [Fact]
    public void GenerateSchedule_crea_una_cuota_por_mes()
    {
        var contract = new RentalContract
        {
            MonthlyRent = 1500m,
            StartDate = new DateOnly(2026, 1, 15),
            EndDate = new DateOnly(2027, 1, 15)
        };
        contract.GenerateSchedule();

        Assert.Equal(12, contract.Installments.Count);
        Assert.Equal(new DateOnly(2026, 1, 15), contract.Installments[0].DueDate);
        Assert.Equal(new DateOnly(2026, 12, 15), contract.Installments[11].DueDate);
        Assert.All(contract.Installments, i => Assert.Equal(1500m, i.Amount));
    }

    [Fact]
    public void RentInstallment_pago_unico_y_vencimiento()
    {
        var inst = new RentInstallment { DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5)), Amount = 100m };
        Assert.True(inst.IsOverdue);
        Assert.True(inst.MarkPaid().IsSuccess);
        Assert.False(inst.IsOverdue);
        Assert.True(inst.MarkPaid().IsFailure); // no doble pago
    }

    [Fact]
    public void Reservation_expira_pasada_la_fecha()
    {
        var r = new Reservation { ExpiresAtUtc = DateTime.UtcNow.AddDays(-1) };
        Assert.True(r.IsExpired);
        r.Expire();
        Assert.Equal("Expired", r.Status);
    }
}

public class ManufacturingTests
{
    [Fact]
    public async Task InvoiceIssued_descuenta_stock_del_almacen()
    {
        var db = TestDb.Create<LogisticsDbContext>();
        var wh = new Warehouse { TenantId = TestIds.TenantId, Name = "Principal" };
        var productId = Guid.NewGuid();
        db.Warehouses.Add(wh);
        db.StockItems.Add(new StockItem { TenantId = TestIds.TenantId, ProductId = productId, WarehouseId = wh.Id, Quantity = 10 });
        await db.SaveChangesAsync();

        var consumer = new InvoiceIssuedConsumer(db, new ConfigurationBuilder().Build(),
            NullLogger<InvoiceIssuedConsumer>.Instance);

        await consumer.Consume(Consume.Of(new InvoiceIssued
        {
            TenantId = TestIds.TenantId,
            InvoiceId = Guid.NewGuid(),
            Number = "F001-00000001",
            Lines = [new InvoiceIssuedLine { ProductId = productId, Quantity = 3 }]
        }));

        var stock = await db.StockItems.SingleAsync();
        Assert.Equal(7, stock.Quantity);
        var movement = await db.StockMovements.SingleAsync();
        Assert.Equal("Out", movement.Type);
        Assert.Equal(3, movement.Quantity);
    }

    [Fact]
    public async Task InvoiceIssued_sin_stock_suficiente_no_descuenta()
    {
        var db = TestDb.Create<LogisticsDbContext>();
        var wh = new Warehouse { TenantId = TestIds.TenantId, Name = "Principal" };
        var productId = Guid.NewGuid();
        db.Warehouses.Add(wh);
        db.StockItems.Add(new StockItem { TenantId = TestIds.TenantId, ProductId = productId, WarehouseId = wh.Id, Quantity = 1 });
        await db.SaveChangesAsync();

        var consumer = new InvoiceIssuedConsumer(db, new ConfigurationBuilder().Build(),
            NullLogger<InvoiceIssuedConsumer>.Instance);

        await consumer.Consume(Consume.Of(new InvoiceIssued
        {
            TenantId = TestIds.TenantId,
            InvoiceId = Guid.NewGuid(),
            Number = "F001-00000002",
            Lines = [new InvoiceIssuedLine { ProductId = productId, Quantity = 5 }]
        }));

        Assert.Equal(1, (await db.StockItems.SingleAsync()).Quantity);
        Assert.Equal(0, await db.StockMovements.CountAsync());
    }

    [Fact]
    public void ProductionOrder_complete_solo_desde_planned()
    {
        var order = new ProductionOrder();
        Assert.True(order.Complete().IsSuccess);
        Assert.Equal("Completed", order.Status);
        Assert.True(order.Complete().IsFailure);
        Assert.True(order.Cancel().IsFailure);
    }
}

public class ProjectTests
{
    [Fact]
    public void Project_calcula_presupuesto_ejecutado()
    {
        var p = new Project
        {
            Budget = 100000m,
            Costs =
            [
                new ProjectCost { Amount = 30000m },
                new ProjectCost { Amount = 25000m }
            ]
        };

        Assert.Equal(55000m, p.TotalCost);
        Assert.Equal(45000m, p.RemainingBudget);
        Assert.Equal(55m, p.ExecutedPercent);
    }
}

public class InvoiceEventTests
{
    [Fact]
    public void Issue_publica_evento_con_lineas_para_logistica()
    {
        var productId = Guid.NewGuid();
        var invoice = new Services.Sales.Domain.Invoice
        {
            TenantId = TestIds.TenantId,
            Number = "F001-00000009",
            Total = 118m,
            Subtotal = 100m,
            TaxAmount = 18m,
            Lines = [new Services.Sales.Domain.InvoiceLine { ProductId = productId, Quantity = 2, NetAmount = 100m, TaxAmount = 18m }]
        };

        var result = invoice.Issue();
        Assert.True(result.IsSuccess);

        var evt = Assert.Single(invoice.DomainEvents.OfType<InvoiceIssued>());
        Assert.Single(evt.Lines);
        Assert.Equal(productId, evt.Lines[0].ProductId);
    }
}
