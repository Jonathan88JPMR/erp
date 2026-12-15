using Xunit;
using Erp.Infrastructure.Persistence;
using Erp.Services.Accounting.Application;
using Erp.Services.Accounting.Domain;
using Erp.Services.Sales.Application;
using Erp.Services.Sales.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Xml.Linq;

namespace Erp.Tests;

public class ProductionReadinessTests
{
    private static IConfiguration Config(params (string k, string v)[] pairs)
    {
        var dict = pairs.ToDictionary(p => p.k, p => (string?)p.v);
        return new ConfigurationBuilder().AddInMemoryCollection(dict).Build();
    }

    [Fact]
    public async Task Secuencias_por_tenant_son_independientes()
    {
        var db = TestDb.Create<Services.Accounting.Infrastructure.AccountingDbContext>();
        var seq = new SequenceGenerator<Services.Accounting.Infrastructure.AccountingDbContext>(db);

        var a1 = await seq.NextForTenantAsync(TestIds.TenantId, "JournalEntry", "JE", 6);
        var b1 = await seq.NextForTenantAsync(TestIds.OtherTenantId, "JournalEntry", "JE", 6);
        var a2 = await seq.NextForTenantAsync(TestIds.TenantId, "JournalEntry", "JE", 6);

        Assert.Equal("JE-000001", a1);
        Assert.Equal("JE-000001", b1); // cada empresa tiene su propio correlativo
        Assert.Equal("JE-000002", a2);
    }

    [Fact]
    public async Task Depreciacion_multi_tenant_respeta_secuencias_por_empresa()
    {
        var db = TestDb.Create<Services.Accounting.Infrastructure.AccountingDbContext>();
        db.FixedAssets.Add(new FixedAsset
        {
            TenantId = TestIds.TenantId, Code = "AF-A", Name = "A", Cost = 12000m, SalvageValue = 0, UsefulLifeMonths = 12
        });
        db.FixedAssets.Add(new FixedAsset
        {
            TenantId = TestIds.OtherTenantId, Code = "AF-B", Name = "B", Cost = 6000m, SalvageValue = 0, UsefulLifeMonths = 6
        });
        await db.SaveChangesAsync();

        var service = new DepreciationService(db, Config(),
            new SequenceGenerator<Services.Accounting.Infrastructure.AccountingDbContext>(db));
        var count = await service.RunForAllTenantsAsync("2026-11", CancellationToken.None);

        Assert.Equal(2, count);
        var entries = await db.JournalEntries.IgnoreQueryFilters().OrderBy(e => e.TenantId).ToListAsync();
        Assert.Equal(2, entries.Count);
        Assert.All(entries, e => Assert.Equal("JE-000001", e.Number)); // cada tenant inicia en 1
        Assert.Equal(1000m, entries.Single(e => e.TenantId == TestIds.TenantId).TotalDebit);
        Assert.Equal(1000m, entries.Single(e => e.TenantId == TestIds.OtherTenantId).TotalDebit);

        // Idempotente: segunda corrida del mismo período no genera nada
        Assert.Equal(0, await service.RunForAllTenantsAsync("2026-11", CancellationToken.None));
    }

    [Fact]
    public void UblBuilder_genera_xml_ubl_valido_con_totales()
    {
        var invoice = new Invoice
        {
            DocumentType = "Factura", Number = "F001-00000001", Currency = "PEN",
            CustomerName = "Cliente SAC", CustomerTaxId = "20512345678"
        };
        // Status es privado; para el test basta con datos de líneas/totales.
        invoice.Lines.Add(new InvoiceLine
        {
            Description = "Servicio", Quantity = 2, UnitPrice = 100,
            TaxCode = "GRAVADA", TaxName = "IGV", TaxRate = 0.18m, NetAmount = 200m, TaxAmount = 36m
        });
        invoice.Recalculate();

        var xml = UblInvoiceBuilder.Build(invoice, "20100070970", "ERP Demo S.A.C.");
        var doc = XDocument.Parse(xml);
        XNamespace cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

        Assert.Equal("2.1", doc.Root!.Element(cbc + "UBLVersionID")!.Value);
        Assert.Equal("F001-00000001", doc.Root.Element(cbc + "ID")!.Value);
        Assert.Equal("01", doc.Root.Element(cbc + "InvoiceTypeCode")!.Value);
        Assert.Equal("236.00", doc.Descendants(cbc + "PayableAmount").Single().Value);
        Assert.False(string.IsNullOrEmpty(UblInvoiceBuilder.ComputeHash(xml)));
    }

    [Fact]
    public async Task SimulatedProvider_rechaza_factura_sin_ruc_cliente()
    {
        var provider = new SimulatedEInvoiceProvider(Config(("Sunat:Ruc", "20100070970")));
        var invoice = new Invoice { DocumentType = "Factura", CustomerTaxId = "12345678" }; // DNI, no RUC

        var result = await provider.SendAsync(invoice, "<xml/>", CancellationToken.None);

        Assert.Equal("Rejected", result.Status);
        Assert.Equal("4017", result.ResponseCode);
    }

    [Fact]
    public async Task SimulatedProvider_acepta_boleta_y_factura_con_ruc()
    {
        var provider = new SimulatedEInvoiceProvider(Config(("Sunat:Ruc", "20100070970")));

        var boleta = await provider.SendAsync(
            new Invoice { DocumentType = "Boleta", Number = "B001-1", CustomerTaxId = "12345678" },
            "<xml/>", CancellationToken.None);
        Assert.Equal("Accepted", boleta.Status);

        var factura = await provider.SendAsync(
            new Invoice { DocumentType = "Factura", Number = "F001-1", CustomerTaxId = "20512345678" },
            "<xml/>", CancellationToken.None);
        Assert.Equal("Accepted", factura.Status);
    }

    [Fact]
    public async Task EInvoiceService_envia_y_es_idempotente()
    {
        var db = TestDb.Create<Services.Sales.Infrastructure.SalesDbContext>();
        var invoice = new Invoice
        {
            TenantId = TestIds.TenantId, DocumentType = "Boleta", Series = "B001",
            Number = "B001-00000001", CustomerName = "Ana", CustomerTaxId = "12345678",
            Currency = "PEN", Total = 118m, Subtotal = 100m, TaxAmount = 18m
        };
        invoice.Lines.Add(new InvoiceLine
        {
            TenantId = TestIds.TenantId, Description = "Item", Quantity = 1, UnitPrice = 100m,
            NetAmount = 100m, TaxAmount = 18m
        });
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();
        // Emitir (Status private set → vía Issue())
        invoice.Issue();
        await db.SaveChangesAsync();

        var config = Config(("Sunat:Ruc", "20100070970"), ("Sunat:BusinessName", "ERP Demo"));
        var service = new EInvoiceService(db, new SimulatedEInvoiceProvider(config), config,
            new FakeCompanyParameters());

        var doc = await service.SendAsync(invoice.Id, CancellationToken.None);
        Assert.Equal("Accepted", doc.Status);
        Assert.Equal("Accepted", invoice.SunatStatus);
        Assert.Contains("Invoice", doc.UblXml);
        Assert.NotEmpty(doc.HashCode);

        // Segundo envío no duplica ni reenvía
        var again = await service.SendAsync(invoice.Id, CancellationToken.None);
        Assert.Same(doc, again);
        Assert.Equal(1, await db.ElectronicDocuments.CountAsync());
    }
}

public class CompanyParametersTaxTests
{
    /// <summary>Stub de parámetros por empresa (sin llamada HTTP a Tenant).</summary>
    private sealed class StubParams(Dictionary<string, System.Text.Json.JsonElement> values)
        : Erp.Infrastructure.Tenancy.ICompanyParameters
    {
        public Task<IReadOnlyDictionary<string, System.Text.Json.JsonElement>> GetAsync(
            CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<string, System.Text.Json.JsonElement>>(values);
    }

    private static EffectiveTaxEngine Engine(decimal? companyRate)
    {
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Sales:Taxes:0:Code"] = "GRAVADA",
                ["Sales:Taxes:0:Name"] = "IGV",
                ["Sales:Taxes:0:Rate"] = "0.18",
            }).Build();

        var parameters = new Dictionary<string, System.Text.Json.JsonElement>();
        if (companyRate.HasValue)
            parameters["taxRate"] = System.Text.Json.JsonDocument
                .Parse(companyRate.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)).RootElement;

        return new EffectiveTaxEngine(config, new StubParams(parameters));
    }

    [Fact]
    public async Task Sin_parametros_usa_la_tasa_de_appsettings()
    {
        var (_, tax, rule) = await Engine(null).CalcLineAsync("GRAVADA", 1, 1000m, CancellationToken.None);
        Assert.Equal(180m, tax);
        Assert.Equal("IGV", rule.Name);
    }

    [Fact]
    public async Task TaxRate_de_la_empresa_sobreescribe_la_tasa()
    {
        var (net, tax, rule) = await Engine(0.21m).CalcLineAsync("GRAVADA", 1, 1000m, CancellationToken.None);
        Assert.Equal(1000m, net);
        Assert.Equal(210m, tax); // IVA 21% en lugar de IGV 18%
        Assert.Equal(0.21m, rule.Rate);
    }
}
