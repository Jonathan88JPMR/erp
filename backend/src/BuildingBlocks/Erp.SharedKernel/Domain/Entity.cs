namespace Erp.SharedKernel.Domain;

public interface IDomainEvent
{
    DateTime OccurredOnUtc { get; }
}

public interface IIntegrationEvent : IDomainEvent
{
    Guid EventId { get; }
    string EventType { get; }
}

/// <summary>Entidad persistida en el contexto de una empresa (tenant).</summary>
public interface ITenantEntity
{
    Guid TenantId { get; set; }
}

public interface IAuditableEntity
{
    DateTime CreatedAtUtc { get; set; }
    string? CreatedBy { get; set; }
    DateTime? UpdatedAtUtc { get; set; }
    string? UpdatedBy { get; set; }
}

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    private readonly List<IDomainEvent> _domainEvents = [];
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
    public void ClearDomainEvents() => _domainEvents.Clear();
}

public abstract class AggregateRoot : Entity
{
    public long Version { get; set; }
}

public abstract class AuditableEntity : Entity, IAuditableEntity
{
    public DateTime CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Marca entidades excluidas de la auditoría automática (evita loops).</summary>
public interface ISkipAudit { }

/// <summary>Base de entidades multi-empresa auditables.</summary>
public abstract class TenantEntity : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    /// <summary>
    /// Campos personalizados definidos por empresa (JSON clave→valor).
    /// Las definiciones viven en el servicio Tenant (CustomFieldDefinition):
    /// cada empresa agrega atributos a entidades según su rubro.
    /// </summary>
    public string CustomFields { get; set; } = "{}";
}
