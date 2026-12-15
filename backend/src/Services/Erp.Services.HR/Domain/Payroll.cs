using Erp.SharedKernel.Contracts;
using Erp.SharedKernel.Domain;

namespace Erp.Services.HR.Domain;

public class Contract : TenantEntity
{
    public Guid EmployeeId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal Salary { get; set; }
    public string Position { get; set; } = string.Empty;
    public string Type { get; set; } = "Indefinido"; // Indefinido, Plazo fijo, Part time
    public bool IsActive { get; set; } = true;
}

/// <summary>Planilla de un período (p.ej. "2026-12"). Open → Closed.</summary>
public class Payroll : TenantEntity
{
    public string Period { get; set; } = string.Empty;
    public string Status { get; private set; } = "Open";
    public List<PayrollLine> Lines { get; set; } = [];

    public decimal GrossAmount => Lines.Where(l => l.Amount > 0).Sum(l => l.Amount);
    public decimal NetAmount => Lines.Sum(l => l.Amount);

    /// <summary>Cierra la planilla y publica EmployeePayrollClosed → Contabilidad provisiona.</summary>
    public Result Close()
    {
        if (Status == "Closed")
            return Result.Failure(new Error("Payroll.Closed", "La planilla ya está cerrada."));
        if (Lines.Count == 0)
            return Result.Failure(new Error("Payroll.Empty", "La planilla no tiene líneas."));

        Status = "Closed";
        Raise(new EmployeePayrollClosed
        {
            PayrollId = Id,
            Period = Period,
            GrossAmount = GrossAmount,
            NetAmount = NetAmount,
            TenantId = TenantId
        });
        return Result.Success();
    }
}

/// <summary>Concepto de planilla: positivo = ingreso, negativo = descuento.</summary>
public class PayrollLine : TenantEntity
{
    public Guid PayrollId { get; set; }
    public Payroll? Payroll { get; set; }
    public Guid EmployeeId { get; set; }
    public string Concept { get; set; } = string.Empty; // Sueldo, Bono, AFP, Impuesto...
    public decimal Amount { get; set; }
}

public class Attendance : TenantEntity
{
    public Guid EmployeeId { get; set; }
    public DateTime Date { get; set; }
    public DateTime? CheckIn { get; set; }
    public DateTime? CheckOut { get; set; }
    public string Type { get; set; } = "Present"; // Present, Absent, Vacation, Permission
}
