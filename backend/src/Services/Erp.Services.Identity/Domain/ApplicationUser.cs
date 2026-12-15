using Erp.SharedKernel.Domain;

namespace Erp.Services.Identity.Domain;

public class ApplicationUser : TenantEntity
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
