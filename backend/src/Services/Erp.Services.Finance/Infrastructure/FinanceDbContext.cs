using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Finance.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Finance.Infrastructure;

public class FinanceDbContext : ErpDbContext
{
    public FinanceDbContext(DbContextOptions<FinanceDbContext> options, ITenantContext tenantContext, ICurrentUser currentUser)
        : base(options, tenantContext, currentUser) { }

    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<Receivable> Receivables => Set<Receivable>();
    public DbSet<Payable> Payables => Set<Payable>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectCost> ProjectCosts => Set<ProjectCost>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();
}
