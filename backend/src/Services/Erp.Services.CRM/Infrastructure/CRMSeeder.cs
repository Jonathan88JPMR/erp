using Erp.Services.CRM.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.CRM.Infrastructure;

/// <summary>Datos iniciales de desarrollo: clientes, propiedades y oportunidades demo.</summary>
public static class CRMSeeder
{
    public static readonly Guid DemoTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task SeedAsync(CRMDbContext db)
    {
        if (!await db.Activities.AnyAsync())
        {
            var clienteDemo = await db.Customers.FirstOrDefaultAsync();
            db.Activities.AddRange(
                new Activity { Type = "Llamada", Subject = "Seguimiento de cotización", CustomerId = clienteDemo?.Id, CustomerName = clienteDemo?.Name ?? "Cliente demo", DueAtUtc = DateTime.UtcNow.AddHours(4), TenantId = DemoTenantId },
                new Activity { Type = "Reunion", Subject = "Presentación de propuesta anual", CustomerId = clienteDemo?.Id, CustomerName = clienteDemo?.Name ?? "Cliente demo", DueAtUtc = DateTime.UtcNow.AddDays(2), AssignedTo = "admin", TenantId = DemoTenantId },
                new Activity { Type = "Tarea", Subject = "Enviar contrato firmado", DueAtUtc = DateTime.UtcNow.AddDays(1), TenantId = DemoTenantId });
            db.Tickets.Add(new Ticket
            {
                Number = "TCK-000001", Subject = "Factura duplicada",
                Description = "El cliente reporta que recibió dos veces la factura F001-00000001",
                CustomerName = "Constructora Andina S.A.C.", Priority = "Alta", TenantId = DemoTenantId
            });
            db.Campaigns.Add(new Campaign
            {
                Name = "Promoción fin de año", Channel = "Email", Audience = "Clients",
                Subject = "Descuentos exclusivos diciembre", Status = "Draft",
                TenantId = DemoTenantId
            });
            await db.SaveChangesAsync();
        }

        if (await db.Customers.AnyAsync())
            return;

        var clientes = new[]
        {
            new Customer { Name = "María Fernández", Phone = "+51 999 111 222", Email = "maria.fernandez@mail.com", DocumentId = "45678901", Stage = "Client", TenantId = DemoTenantId },
            new Customer { Name = "Carlos Quispe", Phone = "+51 988 333 444", Email = "cquispe@mail.com", DocumentId = "10234567", Stage = "Prospect", TenantId = DemoTenantId },
            new Customer { Name = "Constructora Andina S.A.C.", Phone = "+51 1 444 5566", Email = "compras@constructoraandina.pe", DocumentId = "20512345678", Stage = "Client", TenantId = DemoTenantId },
            new Customer { Name = "Lucía Paredes", Phone = "+51 977 555 666", Email = "lucia.paredes@mail.com", DocumentId = "23456789", Stage = "Lead", TenantId = DemoTenantId },
        };
        db.Customers.AddRange(clientes);

        var propiedades = new[]
        {
            new Property { Code = "DEP-101", Title = "Departamento 2 dorm. Miraflores", Type = "Departamento", Address = "Calle Los Pinos 456, Miraflores", Price = 145000m, TenantId = DemoTenantId },
            new Property { Code = "CAS-210", Title = "Casa 3 pisos Surco", Type = "Casa", Address = "Urb. Las Gardenias 789, Santiago de Surco", Price = 320000m, TenantId = DemoTenantId },
            new Property { Code = "LOC-05", Title = "Local comercial Centro", Type = "Local", Address = "Jr. de la Unión 321, Cercado de Lima", Price = 95000m, TenantId = DemoTenantId },
        };
        db.Properties.AddRange(propiedades);

        db.Opportunities.AddRange(
            new Opportunity
            {
                Title = "Venta departamento Miraflores",
                CustomerId = clientes[0].Id, PropertyId = propiedades[0].Id,
                Amount = 145000m, ExpectedCloseDate = DateTime.UtcNow.AddDays(30),
                TenantId = DemoTenantId
            },
            new Opportunity
            {
                Title = "Venta casa Surco",
                CustomerId = clientes[2].Id, PropertyId = propiedades[1].Id,
                Amount = 320000m, ExpectedCloseDate = DateTime.UtcNow.AddDays(60),
                TenantId = DemoTenantId
            });

        await db.SaveChangesAsync();
    }
}
