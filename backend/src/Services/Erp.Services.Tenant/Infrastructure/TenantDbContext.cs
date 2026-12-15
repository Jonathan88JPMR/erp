using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Tenant.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Tenant.Infrastructure;

public class TenantDbContext : ErpDbContext
{
    public TenantDbContext(DbContextOptions<TenantDbContext> options, ITenantContext tenantContext, ICurrentUser currentUser)
        : base(options, tenantContext, currentUser) { }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<SectorTemplate> SectorTemplates => Set<SectorTemplate>();
    public DbSet<CustomFieldDefinition> CustomFieldDefinitions => Set<CustomFieldDefinition>();
}
