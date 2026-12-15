using Erp.SharedKernel.Domain;

namespace Erp.Services.CRM.Domain;

/// <summary>Campaña de marketing por canal sobre un segmento de clientes.</summary>
public class Campaign : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Channel { get; set; } = "Email"; // Email, SMS, WhatsApp
    public string Audience { get; set; } = "All"; // All, Leads, Prospects, Clients
    public string Subject { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string Status { get; set; } = "Draft"; // Draft, Sent, Finished
    public int SentCount { get; set; }
    public DateTime? SentAtUtc { get; set; }

    public void Send(int count)
    {
        Status = "Sent";
        SentCount = count;
        SentAtUtc = DateTime.UtcNow;
    }
    public void Finish() => Status = "Finished";
}
