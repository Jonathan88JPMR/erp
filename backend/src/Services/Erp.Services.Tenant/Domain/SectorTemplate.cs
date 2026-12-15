using Erp.SharedKernel.Domain;

namespace Erp.Services.Tenant.Domain;

/// <summary>
/// Plantilla por rubro: define feature flags, plan de cuentas base y
/// campos personalizados que se copian a la empresa al aplicarla.
/// Global (no se filtra por tenant).
/// </summary>
public class SectorTemplate : AuditableEntity
{
    public string Name { get; set; } = string.Empty; // Inmobiliaria, Retail, Servicios...
    public string Description { get; set; } = string.Empty;
    public string FeatureFlags { get; set; } = "{}"; // JSON con módulos/opciones activos
    public string CustomFieldsSchema { get; set; } = "{}"; // JSON con campos extra por entidad
    public bool IsActive { get; set; } = true;
}
