using System.Linq.Expressions;
using System.Text.Json;
using Erp.Infrastructure.Tenancy;
using Erp.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Persistence;

/// <summary>Mensaje del transactional outbox (eventos pendientes de publicar al bus).</summary>
public class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Type { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DateTime OccurredOnUtc { get; set; }
    public DateTime? ProcessedOnUtc { get; set; }
    public string? Error { get; set; }
}

/// <summary>
/// DbContext base: filtro global por tenant, auditoría automática
/// y persistencia de domain events en el outbox dentro de la misma transacción.
/// </summary>
public abstract class ErpDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Tenant del contexto actual. EF Core evalúa los query filters que
    /// referencian miembros del contexto por instancia, así que el filtro
    /// debe leer el tenant desde aquí y no capturar _tenantContext.
    /// </summary>
    public Guid CurrentTenantId => _tenantContext.TenantId;
    public bool HasTenant => _tenantContext.HasTenant;

    protected ErpDbContext(DbContextOptions options, ITenantContext tenantContext, ICurrentUser currentUser)
        : base(options)
    {
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<OutboxMessage>(b =>
        {
            b.ToTable("outbox_messages");
            b.HasIndex(x => x.ProcessedOnUtc);
        });

        modelBuilder.Entity<DocumentSequence>(b =>
        {
            b.ToTable("document_sequences");
            b.HasIndex(x => new { x.TenantId, x.DocumentType, x.Series }).IsUnique();
        });

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType))
                continue;

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var entityTenant = Expression.Property(parameter, nameof(ITenantEntity.TenantId));
            var context = Expression.Constant(this);
            var body = Expression.OrElse(
                Expression.Not(Expression.Property(context, nameof(HasTenant))),
                Expression.Equal(entityTenant, Expression.Property(context, nameof(CurrentTenantId))));

            modelBuilder.Entity(entityType.ClrType)
                .HasQueryFilter(Expression.Lambda(body, parameter));
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity is ITenantEntity tenant && tenant.TenantId == Guid.Empty && _tenantContext.HasTenant)
                    tenant.TenantId = _tenantContext.TenantId;

                if (entry.Entity is IAuditableEntity added)
                {
                    added.CreatedAtUtc = now;
                    added.CreatedBy = _currentUser.UserId;
                }
            }
            else if (entry.State == EntityState.Modified && entry.Entity is IAuditableEntity modified)
            {
                modified.UpdatedAtUtc = now;
                modified.UpdatedBy = _currentUser.UserId;
            }
        }

        // Auditoría transversal: un EntityChangedAudit por cada cambio persistido.
        var auditEvents = ChangeTracker.Entries<Entity>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                        && e.Entity is not ISkipAudit)
            .Select(e => (object)new Erp.SharedKernel.Contracts.EntityChangedAudit
            {
                EntityName = e.Entity.GetType().Name,
                EntityId = e.Entity.Id,
                Action = e.State.ToString(),
                ChangedBy = _currentUser.UserId,
                TenantId = e.Entity is ITenantEntity t && t.TenantId != Guid.Empty
                    ? t.TenantId
                    : _tenantContext.TenantId
            })
            .ToList();

        foreach (var audit in auditEvents)
        {
            OutboxMessages.Add(new OutboxMessage
            {
                Type = audit.GetType().AssemblyQualifiedName ?? audit.GetType().Name,
                Payload = JsonSerializer.Serialize(audit, audit.GetType()),
                OccurredOnUtc = DateTime.UtcNow
            });
        }

        var entitiesWithEvents = ChangeTracker.Entries<Entity>()
            .Where(e => e.Entity.DomainEvents.Count > 0)
            .Select(e => e.Entity)
            .ToList();

        foreach (var domainEvent in entitiesWithEvents.SelectMany(e => e.DomainEvents))
        {
            OutboxMessages.Add(new OutboxMessage
            {
                Type = domainEvent.GetType().AssemblyQualifiedName ?? domainEvent.GetType().Name,
                Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
                OccurredOnUtc = domainEvent.OccurredOnUtc
            });
        }

        foreach (var entity in entitiesWithEvents)
            entity.ClearDomainEvents();

        return await base.SaveChangesAsync(cancellationToken);
    }
}
