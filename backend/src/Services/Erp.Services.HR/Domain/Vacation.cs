using Erp.SharedKernel.Domain;

namespace Erp.Services.HR.Domain;

/// <summary>Solicitud de vacaciones: Pending → Approved/Rejected.</summary>
public class VacationRequest : TenantEntity
{
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    /// <summary>Días calendario solicitados.</summary>
    public int Days { get; set; }
    public string? Reason { get; set; }
    public string Status { get; private set; } = "Pending"; // Pending, Approved, Rejected
    public string? DecidedBy { get; private set; }
    public DateTime? DecidedAtUtc { get; private set; }

    public Result Approve(string? decidedBy)
    {
        if (Status != "Pending")
            return Result.Failure(new Error("Vacation.Invalid", $"La solicitud no está pendiente ({Status})."));
        Status = "Approved";
        DecidedBy = decidedBy;
        DecidedAtUtc = DateTime.UtcNow;
        return Result.Success();
    }

    public Result Reject(string? decidedBy)
    {
        if (Status != "Pending")
            return Result.Failure(new Error("Vacation.Invalid", $"La solicitud no está pendiente ({Status})."));
        Status = "Rejected";
        DecidedBy = decidedBy;
        DecidedAtUtc = DateTime.UtcNow;
        return Result.Success();
    }
}

/// <summary>
/// Concepto configurable de planilla por empresa/país:
/// Ingreso suma al neto; Descuento/Aporte restan.
/// Calculation: "Percent" (% del sueldo) o "Fixed" (monto fijo).
/// </summary>
public class PayrollConcept : TenantEntity
{
    public string Name { get; set; } = string.Empty; // AFP, ONP, Impuesto 5ta, EsSalud…
    public string Kind { get; set; } = "Descuento"; // Ingreso, Descuento, Aporte
    public string Calculation { get; set; } = "Percent"; // Percent, Fixed
    /// <summary>Porcentaje (0-100) o monto fijo según Calculation.</summary>
    public decimal Value { get; set; }
    /// <summary>País al que aplica (p.ej. "PE"); vacío = aplica a todos.</summary>
    public string? Country { get; set; }
    public bool IsActive { get; set; } = true;
}
