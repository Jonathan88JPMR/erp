using Erp.SharedKernel.Contracts;
using Erp.SharedKernel.Domain;

namespace Erp.Services.CRM.Domain;

/// <summary>Oportunidad de venta en el pipeline (inmobiliario o genérico).</summary>
public class Opportunity : TenantEntity
{
    public static readonly string[] Stages =
        ["New", "Contacted", "Quoted", "Negotiation", "Won", "Lost"];

    public string Title { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public Guid? PropertyId { get; set; }
    public Property? Property { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Stage { get; private set; } = "New";
    public DateTime? ExpectedCloseDate { get; set; }
    public DateTime? ClosedAtUtc { get; set; }

    /// <summary>Mueve la oportunidad de etapa. Al ganarla publica OpportunityWon.</summary>
    public Result ChangeStage(string stage)
    {
        if (!Stages.Contains(stage))
            return Result.Failure(new Error("Opportunity.InvalidStage", $"Etapa '{stage}' no válida."));
        if (Stage is "Won" or "Lost")
            return Result.Failure(new Error("Opportunity.Closed", "La oportunidad ya está cerrada."));

        Stage = stage;

        if (stage == "Won")
        {
            ClosedAtUtc = DateTime.UtcNow;
            Raise(new OpportunityWon
            {
                OpportunityId = Id,
                CustomerId = CustomerId,
                CustomerName = Customer?.Name ?? string.Empty,
                Title = Title,
                Amount = Amount,
                Currency = Currency,
                TenantId = TenantId
            });
        }
        else if (stage == "Lost")
        {
            ClosedAtUtc = DateTime.UtcNow;
        }

        return Result.Success();
    }
}
