using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Identity.Infrastructure;

public class IdentityDbContext : ErpDbContext
{
    public IdentityDbContext(DbContextOptions<IdentityDbContext> options, ITenantContext tenantContext, ICurrentUser currentUser)
        : base(options, tenantContext, currentUser) { }

    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserTenantAccess> UserTenantAccesses => Set<UserTenantAccess>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
}
