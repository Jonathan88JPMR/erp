using Erp.Services.Treasury.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Treasury.Infrastructure;

/// <summary>Datos iniciales de desarrollo: cuentas bancarias demo.</summary>
public static class TreasurySeeder
{
    public static readonly Guid DemoTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task SeedAsync(TreasuryDbContext db)
    {
        if (await db.BankAccounts.AnyAsync())
            return;

        db.BankAccounts.AddRange(
            new BankAccount
            {
                BankName = "BCP",
                AccountNumber = "191-1234567-0-01",
                Currency = "PEN",
                Balance = 50000m,
                TenantId = DemoTenantId
            },
            new BankAccount
            {
                BankName = "Interbank",
                AccountNumber = "200-7654321-0-55",
                Currency = "USD",
                Balance = 12000m,
                TenantId = DemoTenantId
            });

        await db.SaveChangesAsync();
    }
}
