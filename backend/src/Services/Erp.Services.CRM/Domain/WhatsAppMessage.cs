using Erp.SharedKernel.Domain;

namespace Erp.Services.CRM.Domain;

/// <summary>Mensaje individual de una conversación de WhatsApp.</summary>
public class WhatsAppMessage : TenantEntity
{
    public Guid ConversationId { get; set; }
    public WhatsAppConversation? Conversation { get; set; }
    public string Direction { get; set; } = "In"; // In (cliente), Out (agente)
    public string Text { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;
    public string? ExternalMessageId { get; set; } // id de Evolution API
}
