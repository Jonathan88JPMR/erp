using Erp.SharedKernel.Domain;

namespace Erp.Services.Tenant.Domain;

/// <summary>
/// Definición de campo personalizado por empresa y entidad.
/// Ej.: para rubro inmobiliario, Property agrega "m2" (número) y "zona" (texto).
/// Los valores viajan en el JSON CustomFields de cada entidad.
/// </summary>
public class CustomFieldDefinition : TenantEntity
{
    /// <summary>Entidad a la que aplica: "Product", "Customer", "Property"…</summary>
    public string EntityName { get; set; } = string.Empty;
    /// <summary>Clave dentro del JSON CustomFields.</summary>
    public string FieldName { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    /// <summary>text, number, date, bool, select.</summary>
    public string DataType { get; set; } = "text";
    /// <summary>Opciones para DataType=select (JSON array).</summary>
    public string? Options { get; set; }
    public bool IsRequired { get; set; }
}
