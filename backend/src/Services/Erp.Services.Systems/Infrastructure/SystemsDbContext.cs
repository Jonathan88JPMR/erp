using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Systems.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Systems.Infrastructure;

public class SystemsDbContext : ErpDbContext
{
    public SystemsDbContext(DbContextOptions<SystemsDbContext> options, ITenantContext tenantContext, ICurrentUser currentUser)
        : base(options, tenantContext, currentUser) { }

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ApprovalRule> ApprovalRules => Set<ApprovalRule>();
    public DbSet<ApprovalRequest> ApprovalRequests => Set<ApprovalRequest>();
    public DbSet<LegalDocument> LegalDocuments => Set<LegalDocument>();
    public DbSet<StoredDocument> Documents => Set<StoredDocument>();
}
