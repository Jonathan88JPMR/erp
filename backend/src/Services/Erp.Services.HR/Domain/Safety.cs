using Erp.SharedKernel.Domain;

namespace Erp.Services.HR.Domain;

/// <summary>Registro SST: accidente, incidente o enfermedad ocupacional.</summary>
public class SafetyIncident : TenantEntity
{
    public Guid? EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string Type { get; set; } = "Incidente"; // Accidente, Incidente, EnfermedadOcupacional
    public string Severity { get; set; } = "Leve"; // Leve, Moderado, Grave
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Status { get; private set; } = "Reportado"; // Reportado, Investigando, Cerrado
    public string? ActionsTaken { get; set; }

    public void Investigate() { if (Status == "Reportado") Status = "Investigando"; }
    public void Close(string? actions) { if (Status != "Cerrado") { Status = "Cerrado"; ActionsTaken = actions; } }
}

/// <summary>Capacitación/entrenamiento de seguridad y salud en el trabajo.</summary>
public class SafetyTraining : TenantEntity
{
    public string Title { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public DateTime ScheduledAtUtc { get; set; }
    public string? TrainerName { get; set; }
    public int AttendeeCount { get; set; }
    public string Status { get; private set; } = "Programada"; // Programada, Realizada, Cancelada

    public void Complete() { if (Status == "Programada") Status = "Realizada"; }
    public void Cancel() { if (Status == "Programada") Status = "Cancelada"; }
}
