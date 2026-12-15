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
    public DbSet<VacationRequest> VacationRequests => Set<VacationRequest>();
    public DbSet<PayrollConcept> PayrollConcepts => Set<PayrollConcept>();
    public DbSet<SafetyIncident> SafetyIncidents => Set<SafetyIncident>();
    public DbSet<SafetyTraining> SafetyTrainings => Set<SafetyTraining>();
    public DbSet<PerformanceReview> PerformanceReviews => Set<PerformanceReview>();
    public DbSet<JobOpening> JobOpenings => Set<JobOpening>();
    public DbSet<Candidate> Candidates => Set<Candidate>();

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

        modelBuilder.Entity<VacationRequest>(b =>
        {
            b.HasOne(v => v.Employee).WithMany().HasForeignKey(v => v.EmployeeId);
        });
    }
}
