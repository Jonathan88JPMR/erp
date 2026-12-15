using Xunit;
using Erp.Services.Systems.Application;
using Erp.Services.Systems.Infrastructure;
using Erp.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erp.Tests;

public class SystemsConsumersTests
{
    [Fact]
    public async Task EntityChangedAudit_persiste_log_central()
    {
        var db = TestDb.Create<SystemsDbContext>();
        var consumer = new AuditConsumer(db, NullLogger<AuditConsumer>.Instance);

        var evt = new EntityChangedAudit
        {
            TenantId = TestIds.TenantId,
            EntityName = "Payment",
            EntityId = Guid.NewGuid(),
            Action = "Added",
            ChangedBy = "admin"
        };
        await consumer.Consume(Consume.Of(evt));

        var log = await db.AuditLogs.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(evt.EventId, log.EventId);
        Assert.Equal("Payment", log.EntityName);
        Assert.Equal("Added", log.Action);
        Assert.Equal("admin", log.ChangedBy);
    }

    [Fact]
    public async Task EntityChangedAudit_es_idempotente_por_EventId()
    {
        var db = TestDb.Create<SystemsDbContext>();
        var consumer = new AuditConsumer(db, NullLogger<AuditConsumer>.Instance);

        var evt = new EntityChangedAudit
        {
            TenantId = TestIds.TenantId,
            EntityName = "Customer",
            EntityId = Guid.NewGuid(),
            Action = "Modified"
        };
        await consumer.Consume(Consume.Of(evt));
        await consumer.Consume(Consume.Of(evt));

        Assert.Equal(1, await db.AuditLogs.IgnoreQueryFilters().CountAsync());
    }
}
