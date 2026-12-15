using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Erp.Services.Systems.Application;
using Erp.Services.Systems.Domain;
using Erp.Services.Systems.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Erp.Tests;

public class ApprovalFlowTests
{
    private static PurchaseOrder NewPo(decimal amount = 50000m)
    {
        var po = new PurchaseOrder
        {
            TenantId = TestIds.TenantId,
            Number = "OC-0001",
            SupplierName = "Aceros SA",
            Lines = [new PurchaseOrderLine { ProductId = Guid.NewGuid(), Quantity = 1, UnitPrice = amount, TenantId = TestIds.TenantId }]
        };
        return po;
    }

    [Fact]
    public void Send_deja_la_orden_pendiente_de_aprobacion()
    {
        var po = NewPo();
        var result = po.Send("compras01");

        Assert.True(result.IsSuccess);
        Assert.Equal("PendingApproval", po.Status);
        Assert.Contains(po.DomainEvents, e => e is ApprovalRequested);
    }

    [Fact]
    public async Task Sin_regla_la_solicitud_se_auto_aprueba()
    {
        var systemsDb = TestDb.Create<SystemsDbContext>();
        var bus = new Mock<IPublishEndpoint>();
        var consumer = new ApprovalRequestedConsumer(systemsDb, bus.Object,
            NullLogger<ApprovalRequestedConsumer>.Instance);

        var msg = new ApprovalRequested
        {
            TenantId = TestIds.TenantId,
            SourceService = "Logistics",
            EntityType = "PurchaseOrder",
            EntityId = Guid.NewGuid(),
            Amount = 500m
        };
        await consumer.Consume(Consume.Of(msg));

        var req = await systemsDb.ApprovalRequests.IgnoreQueryFilters().SingleAsync();
        Assert.Equal("AutoApproved", req.Status);
        bus.Verify(b => b.Publish(It.Is<ApprovalDecided>(d => d.Approved && d.EntityId == msg.EntityId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Con_regla_queda_pendiente_y_notifica()
    {
        var systemsDb = TestDb.Create<SystemsDbContext>();
        systemsDb.ApprovalRules.Add(new ApprovalRule
        {
            TenantId = TestIds.TenantId,
            EntityType = "PurchaseOrder",
            MinAmount = 10000m
        });
        await systemsDb.SaveChangesAsync();

        var bus = new Mock<IPublishEndpoint>();
        var consumer = new ApprovalRequestedConsumer(systemsDb, bus.Object,
            NullLogger<ApprovalRequestedConsumer>.Instance);

        await consumer.Consume(Consume.Of(new ApprovalRequested
        {
            TenantId = TestIds.TenantId,
            SourceService = "Logistics",
            EntityType = "PurchaseOrder",
            EntityId = Guid.NewGuid(),
            Amount = 50000m,
            Description = "OC-0001 Aceros SA"
        }));

        var req = await systemsDb.ApprovalRequests.IgnoreQueryFilters().SingleAsync();
        Assert.Equal("Pending", req.Status);
        Assert.Single(await systemsDb.Notifications.IgnoreQueryFilters().ToListAsync());
        bus.Verify(b => b.Publish(It.IsAny<ApprovalDecided>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ApprovalDecided_aprueba_la_orden_en_logistica()
    {
        var db = TestDb.Create<LogisticsDbContext>();
        var po = NewPo();
        po.Send("compras01");
        db.PurchaseOrders.Add(po);
        await db.SaveChangesAsync();

        var consumer = new Services.Logistics.Application.ApprovalDecidedConsumer(
            db, NullLogger<Services.Logistics.Application.ApprovalDecidedConsumer>.Instance);

        await consumer.Consume(Consume.Of(new ApprovalDecided
        {
            TenantId = TestIds.TenantId,
            SourceService = "Logistics",
            EntityType = "PurchaseOrder",
            EntityId = po.Id,
            Approved = true,
            DecidedBy = "gerencia"
        }));

        Assert.Equal("Ordered", po.Status);
    }

    [Fact]
    public async Task ApprovalDecided_rechaza_la_orden_en_logistica()
    {
        var db = TestDb.Create<LogisticsDbContext>();
        var po = NewPo();
        po.Send("compras01");
        db.PurchaseOrders.Add(po);
        await db.SaveChangesAsync();

        var consumer = new Services.Logistics.Application.ApprovalDecidedConsumer(
            db, NullLogger<Services.Logistics.Application.ApprovalDecidedConsumer>.Instance);

        await consumer.Consume(Consume.Of(new ApprovalDecided
        {
            TenantId = TestIds.TenantId,
            SourceService = "Logistics",
            EntityType = "PurchaseOrder",
            EntityId = po.Id,
            Approved = false
        }));

        Assert.Equal("Rejected", po.Status);
    }
}
