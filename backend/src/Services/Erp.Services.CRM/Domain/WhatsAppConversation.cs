using Erp.SharedKernel.Domain;

namespace Erp.Services.CRM.Domain;

/// <summary>Conversación de WhatsApp asociada a un cliente (Evolution API).</summary>
public class WhatsAppConversation : TenantEntity
{
    public Guid CustomerId { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string InstanceName { get; set; } = string.Empty;
    public string Status { get; set; } = "Open"; // Open, Assigned, Closed
    public string? AssignedAgentId { get; set; }
    public List<WhatsAppMessage> Messages { get; set; } = [];
}
