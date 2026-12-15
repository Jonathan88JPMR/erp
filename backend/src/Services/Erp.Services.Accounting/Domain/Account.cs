using Erp.SharedKernel.Domain;

namespace Erp.Services.Accounting.Domain;

/// <summary>Cuenta del plan contable (jerárquico por empresa).</summary>
public class Account : TenantEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Activo, Pasivo, Patrimonio, Ingreso, Gasto
    public Guid? ParentId { get; set; }
    public bool IsPostable { get; set; } = true;
}
