using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Tenancy;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Erp.Tests;

/// <summary>Tenant fijo de los tests (el mismo que el seed de Identity).</summary>
public static class TestIds
{
    public static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherTenantId = Guid.Parse("99999999-9999-9999-9999-999999999999");
}

public static class TestDb
{
    /// <summary>Crea un DbContext InMemory aislado por test, con tenant y usuario fijados.</summary>
    public static T Create<T>(Guid? tenantId = null) where T : ErpDbContext
    {
        var options = new DbContextOptionsBuilder<T>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var tenant = new TenantContext();
        tenant.SetTenant(tenantId ?? TestIds.TenantId);

        var user = new CurrentUser();
        user.SetUser("test-user", "tester");

        return (T)Activator.CreateInstance(typeof(T), options, tenant, user)!;
    }
}

public static class Consume
{
    /// <summary>ConsumeContext falso que solo expone el mensaje y un CancellationToken.</summary>
    public static ConsumeContext<T> Of<T>(T message) where T : class
    {
        var mock = new Mock<ConsumeContext<T>>();
        mock.SetupGet(x => x.Message).Returns(message);
        mock.SetupGet(x => x.CancellationToken).Returns(CancellationToken.None);
        return mock.Object;
    }
}
