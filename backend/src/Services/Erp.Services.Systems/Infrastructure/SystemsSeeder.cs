using Erp.Services.Systems.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Systems.Infrastructure;

/// <summary>Datos iniciales de desarrollo: documentos legales de ejemplo.</summary>
public static class SystemsSeeder
{
    public static readonly Guid DemoTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task SeedAsync(SystemsDbContext db)
    {
        if (await db.LegalDocuments.AnyAsync())
            return;

        db.LegalDocuments.AddRange(
            new LegalDocument
            {
                Type = "Contrato", Title = "Contrato de arrendamiento local Av. Demo 123",
                Counterparty = "Inversiones Lima S.A.C.", SignedAtUtc = DateTime.UtcNow.AddYears(-1),
                ExpiresAtUtc = DateTime.UtcNow.AddMonths(4), Amount = 8500m,
                Notes = "Renovación anual automática", TenantId = DemoTenantId
            },
            new LegalDocument
            {
                Type = "Poder", Title = "Poder notarial a gerente general",
                Counterparty = "Ana Torres", SignedAtUtc = DateTime.UtcNow.AddMonths(-6),
                ExpiresAtUtc = DateTime.UtcNow.AddDays(20),
                TenantId = DemoTenantId
            });
        await db.SaveChangesAsync();
    }
}
