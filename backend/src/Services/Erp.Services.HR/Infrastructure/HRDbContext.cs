using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Tenancy;
using Erp.Services.HR.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.HR.Infrastructure;

public class HRDbContext : ErpDbContext
{
    public HRDbContext(DbContextOptions<HRDbContext> options, ITenantContext tenantContext, ICurrentUser currentUser)
        : base(options, tenantContext, currentUser) { }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Payroll> Payrolls => Set<Payroll>();
    public DbSet<PayrollLine> PayrollLines => Set<PayrollLine>();
    public DbSet<Attendance> Attendances => Set<Attendance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Payroll>(b =>
        {
            b.HasMany(p => p.Lines)
                .WithOne(l => l.Payroll)
                .HasForeignKey(l => l.PayrollId)
                .OnDelete(DeleteBehavior.Cascade);
            b.Ignore(p => p.GrossAmount);
            b.Ignore(p => p.NetAmount);
        });
    }
}
