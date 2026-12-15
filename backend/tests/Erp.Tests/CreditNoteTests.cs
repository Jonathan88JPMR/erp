using Xunit;
using Erp.Infrastructure.Persistence;
using Erp.Services.Finance.Application;
using Erp.Services.Finance.Domain;
using Erp.Services.Sales.Application;
using Erp.Services.Sales.Domain;
using Erp.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Xml.Linq;

namespace Erp.Tests;

public class CreditNoteTests
{
    private static InvoiceIssued Evento(Guid invoiceId, string docType = "Factura", decimal total = 1180m,
        decimal net = 1000m, Guid? refId = null) => new()
        {
            TenantId = TestIds.TenantId,
            InvoiceId = invoiceId,
            Number = docType == "NotaCredito" ? "FC01-00000001" : "F001-00000001",
            DocumentType = docType,
            CustomerName = "Cliente SAC",
            NetAmount = net,
            TaxAmount = total - net,
            Total = total,
            Currency = "PEN",
            ReferenceInvoiceId = refId
        };

    [Fact]
    public async Task NotaCredito_reduce_la_cxc_original()
    {
        var db = TestDb.Create<Services.Finance.Infrastructure.FinanceDbContext>();
        var consumer = new InvoiceIssuedConsumer(db, NullLogger<InvoiceIssuedConsumer>.Instance);

        var facturaId = Guid.NewGuid();
        await consumer.Consume(Consume.Of(Evento(facturaId)));
        var cxc = await db.Receivables.SingleAsync();
        Assert.Equal(1180m, cxc.Amount);

        // Cobro parcial previo, luego la NC cubre el resto
        cxc.ApplyPayment(180m);
        await consumer.Consume(Consume.Of(Evento(Guid.NewGuid(), "NotaCredito", refId: facturaId)));

        var ncMemo = await db.Receivables.SingleAsync(r => r.Amount < 0);
        Assert.Equal(-1180m, ncMemo.Amount);
        Assert.Equal(0m, cxc.Amount);
        Assert.Equal("Paid", cxc.Status);
    }

    [Fact]
    public async Task NotaCredito_parcial_deja_saldo_pendiente()
    {
        var db = TestDb.Create<Services.Finance.Infrastructure.FinanceDbContext>();
        var consumer = new InvoiceIssuedConsumer(db, NullLogger<InvoiceIssuedConsumer>.Instance);

        var facturaId = Guid.NewGuid();
        await consumer.Consume(Consume.Of(Evento(facturaId)));
        var cxc = await db.Receivables.SingleAsync();
        cxc.ApplyPayment(500m);

        await consumer.Consume(Consume.Of(Evento(Guid.NewGuid(), "NotaCredito", total: 400m, net: 340m, refId: facturaId)));

        Assert.Equal(780m, cxc.Amount);
        Assert.Equal(500m, cxc.PaidAmount);
        Assert.Equal("Partial", cxc.Status);
    }

    [Fact]
    public async Task NotaCredito_genera_asiento_reverso()
    {
        var db = TestDb.Create<Services.Accounting.Infrastructure.AccountingDbContext>();
        var seq = new SequenceGenerator<Services.Accounting.Infrastructure.AccountingDbContext>(db);
        var consumer = new Services.Accounting.Application.InvoiceIssuedConsumer(
            db, new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build(), seq,
            NullLogger<Services.Accounting.Application.InvoiceIssuedConsumer>.Instance);

        await consumer.Consume(Consume.Of(Evento(Guid.NewGuid(), "NotaCredito", refId: Guid.NewGuid())));

        var entry = await db.JournalEntries.SingleAsync();
        Assert.Equal("Posted", entry.Status);
        Assert.Equal(1180m, entry.Lines.Single(l => l.AccountCode == "121").Credit); // CxC al haber
        Assert.Equal(1000m, entry.Lines.Single(l => l.AccountCode == "70").Debit);   // ventas al debe
        Assert.Equal(180m, entry.Lines.Single(l => l.AccountCode == "40").Debit);    // IGV al debe
        Assert.Equal(entry.TotalDebit, entry.TotalCredit);
    }

    [Fact]
    public async Task NotaCredito_devuelve_stock_al_almacen()
    {
        var db = TestDb.Create<Services.Logistics.Infrastructure.LogisticsDbContext>();
        var warehouse = new Services.Logistics.Domain.Warehouse
        {
            TenantId = TestIds.TenantId, Name = "Principal"
        };
        var productId = Guid.NewGuid();
        db.Warehouses.Add(warehouse);
        db.StockItems.Add(new Services.Logistics.Domain.StockItem
        {
            TenantId = TestIds.TenantId, ProductId = productId, WarehouseId = warehouse.Id, Quantity = 5
        });
        await db.SaveChangesAsync();

        var consumer = new Services.Logistics.Application.InvoiceIssuedConsumer(
            db, new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build(),
            NullLogger<Services.Logistics.Application.InvoiceIssuedConsumer>.Instance);

        var evt = Evento(Guid.NewGuid(), "NotaCredito", refId: Guid.NewGuid());
        evt.Lines.Add(new InvoiceIssuedLine { ProductId = productId, Quantity = 3, UnitPrice = 100 });
        await consumer.Consume(Consume.Of(evt));

        var stock = await db.StockItems.SingleAsync();
        Assert.Equal(8m, stock.Quantity);
        var movement = await db.StockMovements.SingleAsync();
        Assert.Equal("In", movement.Type);
    }

    [Fact]
    public void UblBuilder_genera_credit_note_con_referencia()
    {
        var nc = new Invoice
        {
            DocumentType = "NotaCredito", Number = "FC01-00000001", Currency = "PEN",
            CustomerName = "Cliente SAC", CustomerTaxId = "20512345678",
            ReferenceNumber = "F001-00000001", ReferenceReason = "Anulación de la operación"
        };
        nc.Lines.Add(new InvoiceLine
        {
            Description = "Servicio", Quantity = 1, UnitPrice = 1000,
            TaxCode = "GRAVADA", TaxName = "IGV", TaxRate = 0.18m, NetAmount = 1000m, TaxAmount = 180m
        });
        nc.Recalculate();

        var xml = UblInvoiceBuilder.Build(nc, "20100070970", "ERP Demo S.A.C.");
        var doc = XDocument.Parse(xml);
        XNamespace cn = "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2";
        XNamespace cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        XNamespace cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

        Assert.Equal(cn + "CreditNote", doc.Root!.Name);
        var discrepancy = doc.Root.Element(cac + "DiscrepancyResponse");
        Assert.Equal("F001-00000001", discrepancy!.Element(cbc + "ReferenceID")!.Value);
        Assert.Equal("01", discrepancy.Element(cbc + "ResponseCode")!.Value);
        Assert.Equal("1180.00", doc.Root.Descendants(cbc + "PayableAmount").Single().Value);
    }
}
