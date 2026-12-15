using Erp.Infrastructure.Security;
using Erp.Services.HR.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.HR.Controllers;

/// <summary>Beneficios sociales Perú: gratificación (jul/dic) y CTS acumulada por empleado.</summary>
[ApiController]
[Route("api/[controller]")]
public class BenefitsController : ControllerBase
{
    private readonly HRDbContext _db;

    public BenefitsController(HRDbContext db) => _db = db;

    public record EmployeeBenefits(
        Guid EmployeeId, string EmployeeName, string Position, decimal Salary,
        DateTime HireDate, int MonthsInSemester,
        decimal Gratificacion, decimal BonificacionExtraordinaria, decimal GratificacionTotal,
        decimal RemuneracionComputable, decimal CtsSemestre, decimal CtsDepositMayo, decimal CtsDepositNoviembre);

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var employees = await _db.Employees.ToListAsync(ct);
        var now = DateTime.UtcNow.Date;
        // Semestre gratificación/CTS vigente: nov-abr (depósito mayo) o may-oct (depósito nov)
        var semStart = now.Month >= 5 && now.Month <= 10 ? new DateTime(now.Year, 5, 1)
            : now.Month >= 11 ? new DateTime(now.Year, 11, 1) : new DateTime(now.Year - 1, 11, 1);
        var semEnd = semStart.AddMonths(6).AddDays(-1);

        var result = employees.Select(e =>
        {
            var desde = e.HireDate.Date > semStart ? e.HireDate.Date : semStart;
            var months = Math.Max(0, (int)Math.Round((Math.Min(semEnd.Ticks, now.Ticks) - desde.Ticks)
                / TimeSpan.TicksPerDay / 30.0, MidpointRounding.AwayFromZero));
            var grati = e.Salary; // 1 remuneración; asignación familiar se suma vía conceptos
            var bonif = Math.Round(grati * 0.09m, 2); // bonificación extraordinaria EsSalud
            var remComp = e.Salary + e.Salary / 6m; // + 1/6 gratificación
            var cts = Math.Round(remComp / 12m * months, 2);
            return new EmployeeBenefits(
                e.Id, $"{e.FirstName} {e.LastName}", e.Position, e.Salary,
                e.HireDate, months,
                grati, bonif, grati + bonif,
                Math.Round(remComp, 2), cts, cts, cts);
        }).OrderBy(x => x.EmployeeName).ToList();

        return Ok(new { semester = $"{semStart:yyyy-MM} a {semEnd:yyyy-MM}", benefits = result });
    }
}
