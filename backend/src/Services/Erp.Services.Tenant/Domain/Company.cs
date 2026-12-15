using Erp.SharedKernel.Domain;

namespace Erp.Services.Tenant.Domain;

/// <summary>Empresa (tenant). El rubro define plantillas de configuración.</summary>
public class Company : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string TaxId { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty; // Inmobiliaria, Retail, Servicios, Manufactura, Construcción
    public string Currency { get; set; } = "PEN";
    public string FeatureFlags { get; set; } = "{}"; // JSON: módulos activos, opciones por rubro
    /// <summary>
    /// JSON de parámetros operativos de la empresa: taxRate, taxName, costingMethod
    /// (PEPS/UEPS/Promedio), invoiceSeries, quoteSeries, fiscalYearStart, etc.
    /// Los servicios los consultan vía GET /api/companies/{id}/parameters.
    /// </summary>
    public string Parameters { get; set; } = "{}";
    public Guid? SectorTemplateId { get; set; }
    public bool IsActive { get; set; } = true;

    // Branding configurable por empresa (white-label)
    /// <summary>Nombre visible en la UI; si está vacío se usa Name.</summary>
    public string? DisplayName { get; set; }
    /// <summary>Logo como data URL base64 (data:image/png;base64,...).</summary>
    public string? LogoData { get; set; }
    public string PrimaryColor { get; set; } = "#4f46e5";
    public string SecondaryColor { get; set; } = "#0ea5e9";
}
