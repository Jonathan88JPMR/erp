using Erp.SharedKernel.Domain;

namespace Erp.Services.CRM.Domain;

/// <summary>Contrato de alquiler: genera su cronograma de cuotas mensuales.</summary>
public class RentalContract : TenantEntity
{
    public string Number { get; set; } = string.Empty;
    public Guid PropertyId { get; set; }
    public Property? Property { get; set; }
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal MonthlyRent { get; set; }
    public decimal Deposit { get; set; }
    public string Currency { get; set; } = "USD";
    public string Status { get; private set; } = "Active"; // Active, Finished, Terminated

    public List<RentInstallment> Installments { get; set; } = [];

    /// <summary>Genera las cuotas mensuales del contrato (una por mes, día de inicio).</summary>
    public void GenerateSchedule()
    {
        var n = 0;
        for (var d = StartDate; d < EndDate; d = d.AddMonths(1))
        {
            Installments.Add(new RentInstallment
            {
                Number = ++n,
                DueDate = d,
                Amount = MonthlyRent
            });
        }
    }

    public Result Terminate()
    {
        if (Status != "Active")
            return Result.Failure(new Error("Rental.NotActive", "El contrato no está activo."));
        Status = "Terminated";
        return Result.Success();
    }
}

/// <summary>Cuota mensual de alquiler.</summary>
public class RentInstallment : TenantEntity
{
    public Guid RentalContractId { get; set; }
    public RentalContract? RentalContract { get; set; }
    public int Number { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; private set; } = "Pending"; // Pending, Paid
    public DateTime? PaidAtUtc { get; private set; }

    public bool IsOverdue => Status == "Pending" && DueDate < DateOnly.FromDateTime(DateTime.UtcNow);

    public Result MarkPaid()
    {
        if (Status == "Paid")
            return Result.Failure(new Error("RentInstallment.Paid", "La cuota ya está pagada."));
        Status = "Paid";
        PaidAtUtc = DateTime.UtcNow;
        return Result.Success();
    }
}

/// <summary>Reserva de propiedad con vencimiento (libera la unidad al caducar).</summary>
public class Reservation : TenantEntity
{
    public Guid PropertyId { get; set; }
    public Property? Property { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public string Status { get; private set; } = "Active"; // Active, Expired, Confirmed, Cancelled

    public bool IsExpired => Status == "Active" && ExpiresAtUtc < DateTime.UtcNow;

    public void Expire() { if (IsExpired) Status = "Expired"; }
    public void Cancel() { if (Status == "Active") Status = "Cancelled"; }
    public void Confirm() { if (Status == "Active") Status = "Confirmed"; }
}
