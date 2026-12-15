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

/// <summary>Parámetros de empresa vacíos para tests (fuerza el fallback por configuración).</summary>
public sealed class FakeCompanyParameters : ICompanyParameters
{
    public Task<IReadOnlyDictionary<string, System.Text.Json.JsonElement>> GetAsync(
        CancellationToken ct = default)
        => Task.FromResult<IReadOnlyDictionary<string, System.Text.Json.JsonElement>>(
            new Dictionary<string, System.Text.Json.JsonElement>());
}

public static class LogisticsTestFactory
{
    /// <summary>Consumer de facturas de Logística con costing PEPS y bus en memoria.</summary>
    public static Erp.Services.Logistics.Application.InvoiceIssuedConsumer InvoiceConsumer(
        Erp.Services.Logistics.Infrastructure.LogisticsDbContext db,
        Microsoft.Extensions.Configuration.IConfiguration? config = null,
        IPublishEndpoint? bus = null)
    {
        config ??= new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        var costing = new Erp.Services.Logistics.Application.CostingService(
            db, new FakeCompanyParameters(), config);
        return new Erp.Services.Logistics.Application.InvoiceIssuedConsumer(
            db, costing, bus ?? new Mock<IPublishEndpoint>().Object, config,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Erp.Services.Logistics.Application.InvoiceIssuedConsumer>.Instance);
    }
}
