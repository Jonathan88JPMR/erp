using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Accounting.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Accounting.Infrastructure;

public class AccountingDbContext : ErpDbContext
{
    public AccountingDbContext(DbContextOptions<AccountingDbContext> options, ITenantContext tenantContext, ICurrentUser currentUser)
        : base(options, tenantContext, currentUser) { }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalLine> JournalLines => Set<JournalLine>();
    public DbSet<FixedAsset> FixedAssets => Set<FixedAsset>();
    public DbSet<CostCenter> CostCenters => Set<CostCenter>();
    public DbSet<AccountingPeriod> AccountingPeriods => Set<AccountingPeriod>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<JournalEntry>(b =>
        {
            b.HasIndex(e => e.Number);
            b.HasMany(e => e.Lines)
                .WithOne(l => l.JournalEntry)
                .HasForeignKey(l => l.JournalEntryId)
                .OnDelete(DeleteBehavior.Cascade);
            b.Ignore(e => e.TotalDebit);
            b.Ignore(e => e.TotalCredit);
        });

        modelBuilder.Entity<AccountingPeriod>(b =>
        {
            b.HasIndex(p => new { p.TenantId, p.Period }).IsUnique();
        });
    }
}
