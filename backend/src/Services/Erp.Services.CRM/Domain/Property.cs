using Erp.SharedKernel.Domain;

namespace Erp.Services.CRM.Domain;

/// <summary>Propiedad inmobiliaria (rubro inmobiliario).</summary>
public class Property : TenantEntity
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Casa, Departamento, Terreno, Oficina, Local
    public string Address { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "USD";
    public string Status { get; set; } = "Available"; // Available, Reserved, Sold
}
