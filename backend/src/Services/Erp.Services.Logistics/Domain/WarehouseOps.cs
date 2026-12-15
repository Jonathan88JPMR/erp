using Erp.SharedKernel.Domain;

namespace Erp.Services.Logistics.Domain;

/// <summary>Ubicación (bin) física dentro de un almacén: pasillo-estante-nivel.</summary>
public class Location : TenantEntity
{
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public string Code { get; set; } = string.Empty; // A-01-03
    public string? Description { get; set; }
}

/// <summary>Activo fijo / equipo sujeto a mantenimiento.</summary>
public class Asset : TenantEntity
{
    public string Code { get; set; } = string.Empty; // ACT-001
    public string Name { get; set; } = string.Empty;
    public string? SerialNo { get; set; }
    public Guid? WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public string Status { get; set; } = "Active"; // Active, InMaintenance, Inactive
}

/// <summary>Orden de mantenimiento preventivo o correctivo sobre un activo.</summary>
public class MaintenanceOrder : TenantEntity
{
    public string Number { get; set; } = string.Empty; // OM-000001
    public Guid AssetId { get; set; }
    public Asset? Asset { get; set; }
    public string Type { get; set; } = "Preventivo"; // Preventivo, Correctivo
    public string Description { get; set; } = string.Empty;
    public DateTime ScheduledAtUtc { get; set; }
    public string? Technician { get; set; }
    public decimal Cost { get; set; }
    public string Status { get; set; } = "Open"; // Open, InProgress, Done, Cancelled

    public void Start() => Status = "InProgress";
    public void Complete(decimal cost)
    {
        Status = "Done";
        Cost = cost;
    }
    public void Cancel() => Status = "Cancelled";
}
