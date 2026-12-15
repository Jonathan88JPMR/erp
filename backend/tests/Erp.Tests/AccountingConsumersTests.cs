using Xunit;
using Erp.Infrastructure.Persistence;
using Erp.Services.Accounting.Application;
using Erp.Services.Accounting.Domain;
using Erp.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erp.Tests;

public class AccountingConsumersTests
{
    private static IConfiguration EmptyConfig() => new ConfigurationBuilder().Build();

    [Fact]
    public async Task PaymentReceived_crea_asiento_cuadrado_y_contabilizado()
    {
        var db = TestDb.Create<Services.Accounting.Infrastructure.AccountingDbContext>();
        var consumer = new Services.Accounting.Application.PaymentReceivedConsumer(
            db, EmptyConfig(), new SequenceGenerator<Services.Accounting.Infrastructure.AccountingDbContext>(db),
            NullLogger<Services.Accounting.Application.PaymentReceivedConsumer>.Instance);

        var paymentId = Guid.NewGuid();
        await consumer.Consume(Consume.Of(new PaymentReceived
        {
            TenantId = TestIds.TenantId,
            PaymentId = paymentId,
            Reference = "C-001",
            CustomerName = "Acme SAC",
            Amount = 1500m,
            Currency = "PEN"
        }));

        var entry = await db.JournalEntries.IgnoreQueryFilters().SingleAsync();
        Assert.Equal("Posted", entry.Status);
        Assert.Equal($"PaymentReceived:{paymentId}", entry.SourceEvent);
        Assert.Equal(entry.TotalDebit, entry.TotalCredit);
        Assert.Equal(1500m, entry.TotalDebit);
        Assert.Equal("101", entry.Lines.Single(l => l.Debit > 0).AccountCode);
        Assert.Equal("121", entry.Lines.Single(l => l.Credit > 0).AccountCode);
    }

    [Fact]
    public async Task PaymentReceived_es_idempotente_por_PaymentId()
    {
        var db = TestDb.Create<Services.Accounting.Infrastructure.AccountingDbContext>();
        var consumer = new Services.Accounting.Application.PaymentReceivedConsumer(
            db, EmptyConfig(), new SequenceGenerator<Services.Accounting.Infrastructure.AccountingDbContext>(db),
            NullLogger<Services.Accounting.Application.PaymentReceivedConsumer>.Instance);

        var evt = new PaymentReceived { TenantId = TestIds.TenantId, PaymentId = Guid.NewGuid(), Amount = 100m };
        await consumer.Consume(Consume.Of(evt));
        await consumer.Consume(Consume.Of(evt));

        Assert.Equal(1, await db.JournalEntries.IgnoreQueryFilters().CountAsync());
    }

    [Fact]
    public async Task PayrollClosed_crea_asiento_de_provision()
    {
        var db = TestDb.Create<Services.Accounting.Infrastructure.AccountingDbContext>();
        var consumer = new PayrollClosedConsumer(
            db, EmptyConfig(), new SequenceGenerator<Services.Accounting.Infrastructure.AccountingDbContext>(db),
            NullLogger<PayrollClosedConsumer>.Instance);

        var payrollId = Guid.NewGuid();
        await consumer.Consume(Consume.Of(new EmployeePayrollClosed
        {
            TenantId = TestIds.TenantId,
            PayrollId = payrollId,
            Period = "2026-11",
            GrossAmount = 25000m,
            NetAmount = 21000m
        }));

        var entry = await db.JournalEntries.IgnoreQueryFilters().SingleAsync();
        Assert.Equal("Posted", entry.Status);
        Assert.Equal($"EmployeePayrollClosed:{payrollId}", entry.SourceEvent);
        Assert.Equal(25000m, entry.TotalDebit);
        Assert.Equal("62", entry.Lines.Single(l => l.Debit > 0).AccountCode);
        Assert.Equal("41", entry.Lines.Single(l => l.Credit > 0).AccountCode);
    }

    [Fact]
    public void JournalEntry_Post_rechaza_asiento_descuadrado()
    {
        var entry = new JournalEntry
        {
            TenantId = TestIds.TenantId,
            Number = "JE-999999",
            Lines = [new JournalLine { AccountCode = "101", Debit = 100m }]
        };

        var result = entry.Post();

        Assert.True(result.IsFailure);
        Assert.Equal("Draft", entry.Status);
    }

    [Fact]
    public void JournalEntry_Post_rechaza_doble_contabilizacion()
    {
        var entry = new JournalEntry
        {
            TenantId = TestIds.TenantId,
            Number = "JE-999998",
            Lines =
            [
                new JournalLine { AccountCode = "101", Debit = 100m },
                new JournalLine { AccountCode = "121", Credit = 100m }
            ]
        };

        Assert.True(entry.Post().IsSuccess);
        Assert.True(entry.Post().IsFailure);
        Assert.Equal("Posted", entry.Status);
    }
}
