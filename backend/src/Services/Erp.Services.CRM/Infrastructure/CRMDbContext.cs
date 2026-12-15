using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Tenancy;
using Erp.Services.CRM.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.CRM.Infrastructure;

public class CRMDbContext : ErpDbContext
{
    public CRMDbContext(DbContextOptions<CRMDbContext> options, ITenantContext tenantContext, ICurrentUser currentUser)
        : base(options, tenantContext, currentUser) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();
    public DbSet<WhatsAppConversation> WhatsAppConversations => Set<WhatsAppConversation>();
    public DbSet<WhatsAppMessage> WhatsAppMessages => Set<WhatsAppMessage>();
    public DbSet<RentalContract> RentalContracts => Set<RentalContract>();
    public DbSet<RentInstallment> RentInstallments => Set<RentInstallment>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Opportunity>(b =>
        {
            b.HasOne(o => o.Customer).WithMany().HasForeignKey(o => o.CustomerId);
            b.HasOne(o => o.Property).WithMany().HasForeignKey(o => o.PropertyId);
        });

        modelBuilder.Entity<WhatsAppConversation>(b =>
        {
            b.HasMany(c => c.Messages)
                .WithOne(m => m.Conversation)
                .HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
