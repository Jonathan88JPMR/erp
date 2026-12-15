using Erp.Services.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Identity.Infrastructure;

/// <summary>Datos iniciales de desarrollo: rol Administrador y usuario admin/admin123.</summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(IdentityDbContext db)
    {
        if (await db.Users.AnyAsync())
            return;

        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var role = new Role
        {
            Name = "Administrador",
            Description = "Acceso total al sistema",
            TenantId = tenantId
        };
        db.Roles.Add(role);
        db.RolePermissions.Add(new RolePermission
        {
            RoleId = role.Id,
            Code = "*",
            TenantId = tenantId
        });

        var admin = new ApplicationUser
        {
            Username = "admin",
            Email = "admin@erp.local",
            TenantId = tenantId
        };
        admin.PasswordHash = new PasswordHasher<ApplicationUser>().HashPassword(admin, "admin123");
        db.Users.Add(admin);
        db.UserRoles.Add(new UserRole { UserId = admin.Id, RoleId = role.Id, TenantId = tenantId });
        db.UserTenantAccesses.Add(new UserTenantAccess { UserId = admin.Id, TenantId = tenantId });

        // Roles por módulo para demostrar permisos granulares.
        var vendedor = new Role { Name = "Vendedor", Description = "Ventas y CRM", TenantId = tenantId };
        var contador = new Role { Name = "Contador", Description = "Contabilidad, finanzas y tesorería", TenantId = tenantId };
        db.Roles.AddRange(vendedor, contador);
        db.RolePermissions.AddRange(
            new RolePermission { RoleId = vendedor.Id, Code = "sales.*", TenantId = tenantId },
            new RolePermission { RoleId = vendedor.Id, Code = "crm.*", TenantId = tenantId },
            new RolePermission { RoleId = contador.Id, Code = "accounting.*", TenantId = tenantId },
            new RolePermission { RoleId = contador.Id, Code = "finance.*", TenantId = tenantId },
            new RolePermission { RoleId = contador.Id, Code = "treasury.*", TenantId = tenantId });

        var vendedorUser = new ApplicationUser
        {
            Username = "vendedor",
            Email = "vendedor@erp.local",
            TenantId = tenantId
        };
        vendedorUser.PasswordHash = new PasswordHasher<ApplicationUser>().HashPassword(vendedorUser, "vendedor123");
        db.Users.Add(vendedorUser);
        db.UserRoles.Add(new UserRole { UserId = vendedorUser.Id, RoleId = vendedor.Id, TenantId = tenantId });
        db.UserTenantAccesses.Add(new UserTenantAccess { UserId = vendedorUser.Id, TenantId = tenantId });

        await db.SaveChangesAsync();
    }
}
