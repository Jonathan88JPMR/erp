using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Treasury.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Treasury.Infrastructure;

public class TreasuryDbContext : ErpDbContext
{
    public TreasuryDbContext(DbContextOptions<TreasuryDbContext> options, ITenantContext tenantContext, ICurrentUser currentUser)
        : base(options, tenantContext, currentUser) { }

    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<BankMovement> BankMovements => Set<BankMovement>();
    public DbSet<Payment> Payments => Set<Payment>();
}
