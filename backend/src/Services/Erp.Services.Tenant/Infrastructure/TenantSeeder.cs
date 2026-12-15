using Erp.Services.Tenant.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Tenant.Infrastructure;

/// <summary>Datos iniciales: empresa demo (misma GUID que el seed de Identity) y rubros.</summary>
public static class TenantSeeder
{
    public static readonly Guid DemoCompanyId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task SeedAsync(TenantDbContext db)
    {
        if (await db.SectorTemplates.AnyAsync())
            return;

        db.SectorTemplates.AddRange(
            new SectorTemplate
            {
                Name = "Inmobiliaria",
                Description = "Empresas de bienes raíces: propiedades, agentes, CRM con WhatsApp.",
                FeatureFlags = """{"modules":{"crm":true,"properties":true,"whatsapp":true,"accounting":true,"treasury":true},"currency":"USD"}"""
            },
            new SectorTemplate
            {
                Name = "Retail",
                Description = "Comercio minorista: inventario, punto de venta, compras.",
                FeatureFlags = """{"modules":{"logistics":true,"pos":true,"accounting":true,"treasury":true}}"""
            },
            new SectorTemplate
            {
                Name = "Servicios",
                Description = "Empresas de servicios profesionales.",
                FeatureFlags = """{"modules":{"crm":true,"accounting":true,"finance":true,"treasury":true,"hr":true}}"""
            });

        if (!await db.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == DemoCompanyId))
        {
            db.Companies.Add(new Company
            {
                Id = DemoCompanyId,
                TenantId = DemoCompanyId,
                Name = "Inmobiliaria Demo S.A.C.",
                TaxId = "20100000001",
                Sector = "Inmobiliaria",
                Currency = "USD",
                Parameters = """{"taxName":"IGV","taxRate":0.18,"costingMethod":"PEPS","invoiceSeries":"F001","ticketSeries":"B001","quoteSeries":"COT","orderSeries":"OV","fiscalYearStart":"01-01","receivableAccount":"121","salesAccount":"70","taxPayableAccount":"40"}"""
            });
        }

        await db.SaveChangesAsync();
    }
}
