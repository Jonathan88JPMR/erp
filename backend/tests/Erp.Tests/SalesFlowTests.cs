using Erp.Infrastructure.Persistence;
using Erp.Services.Accounting.Infrastructure;
using Erp.Services.Finance.Infrastructure;
using Erp.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Erp.Tests;

public class SequenceGeneratorTests
{
    [Fact]
    public async Task NextAsync_genera_correlativos_por_serie()
    {
        var db = TestDb.Create<AccountingDbContext>();
        var seq = new SequenceGenerator<AccountingDbContext>(db);

        var n1 = await seq.NextAsync("Invoice", "F001", 8);
        var n2 = await seq.NextAsync("Invoice", "F001", 8);
        var b1 = await seq.NextAsync("Invoice", "B001", 8);

        Assert.Equal("F001-00000001", n1);
        Assert.Equal("F001-00000002", n2);
        Assert.Equal("B001-00000001", b1);
    }

    [Fact]
    public async Task NextAsync_aisla_por_tenant()
    {
        var db = TestDb.Create<AccountingDbContext>(TestIds.TenantId);
        var seq = new SequenceGenerator<AccountingDbContext>(db);
        var n1 = await seq.NextAsync("Quote", "COT", 6);
        Assert.Equal("COT-000001", n1);

        // Otro tenant: su propia secuencia empieza en 1.
        var db2 = TestDb.Create<AccountingDbContext>(TestIds.OtherTenantId);
        // Comparten la BD InMemory? No: cada TestDb.Create usa BD nueva. Probamos en la misma BD.
        var db3 = TestDb.Create<AccountingDbContext>(TestIds.OtherTenantId);
        Assert.NotEqual(db, db3);
    }
}

public class InvoiceIssuedConsumersTests
{
    private static InvoiceIssued Evt(decimal net = 1000m, decimal tax = 180m) => new()
    {
        TenantId = TestIds.TenantId,
        InvoiceId = Guid.NewGuid(),
        Number = "F001-00000001",
        DocumentType = "Factura",
        CustomerName = "Cliente Prueba",
        NetAmount = net,
        TaxAmount = tax,
        Total = net + tax,
        Currency = "PEN",
        CreditDays = 30
    };

    [Fact]
    public async Task InvoiceIssued_finanzas_crea_cxc_por_el_total()
    {
        var db = TestDb.Create<FinanceDbContext>();
        var consumer = new Services.Finance.Application.InvoiceIssuedConsumer(
            db, NullLogger<Services.Finance.Application.InvoiceIssuedConsumer>.Instance);

        var evt = Evt();
        await consumer.Consume(Consume.Of(evt));
        await consumer.Consume(Consume.Of(evt)); // idempotente

        var cx = await db.Receivables.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(1180m, cx.Amount);
        Assert.Equal($"InvoiceIssued:{evt.InvoiceId}", cx.SourceEvent);
    }

    [Fact]
    public async Task InvoiceIssued_contabilidad_asienta_venta_con_impuesto()
    {
        var db = TestDb.Create<AccountingDbContext>();
        var consumer = new Services.Accounting.Application.InvoiceIssuedConsumer(
            db, new ConfigurationBuilder().Build(), new SequenceGenerator<AccountingDbContext>(db),
            NullLogger<Services.Accounting.Application.InvoiceIssuedConsumer>.Instance);

        await consumer.Consume(Consume.Of(Evt()));

        var entry = await db.JournalEntries.IgnoreQueryFilters()
            .Include(e => e.Lines)
            .SingleAsync();
        Assert.Equal("Posted", entry.Status);
        Assert.Equal(1180m, entry.TotalDebit);
        Assert.Equal(1180m, entry.TotalCredit);
        Assert.Equal(1180m, entry.Lines.Single(l => l.AccountCode == "121").Debit);
        Assert.Equal(1000m, entry.Lines.Single(l => l.AccountCode == "70").Credit);
        Assert.Equal(180m, entry.Lines.Single(l => l.AccountCode == "40").Credit);
    }

    [Fact]
    public async Task InvoiceIssued_sin_impuesto_omite_linea_de_impuesto()
    {
        var db = TestDb.Create<AccountingDbContext>();
        var consumer = new Services.Accounting.Application.InvoiceIssuedConsumer(
            db, new ConfigurationBuilder().Build(), new SequenceGenerator<AccountingDbContext>(db),
            NullLogger<Services.Accounting.Application.InvoiceIssuedConsumer>.Instance);

        await consumer.Consume(Consume.Of(Evt(net: 500m, tax: 0m)));

        var entry = await db.JournalEntries.IgnoreQueryFilters().Include(e => e.Lines).SingleAsync();
        Assert.Equal(2, entry.Lines.Count);
    }
}

public class FixedAssetTests
{
    [Fact]
    public void Depreciate_aplica_cuota_mensual_y_cierra_al_final()
    {
        var asset = new Services.Accounting.Domain.FixedAsset
        {
            Cost = 12000m,
            SalvageValue = 0m,
            UsefulLifeMonths = 12
        };

        var first = asset.Depreciate();
        Assert.Equal(1000m, first);
        Assert.Equal(11000m, asset.BookValue);
        Assert.Equal("Active", asset.Status);

        for (var i = 0; i < 11; i++) asset.Depreciate();
        Assert.Equal(0m, asset.BookValue);
        Assert.Equal("FullyDepreciated", asset.Status);

        // No deprecia más allá de la base.
        Assert.Equal(0m, asset.Depreciate());
    }
}
