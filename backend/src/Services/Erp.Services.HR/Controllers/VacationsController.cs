using Erp.Infrastructure.Security;
using Erp.Infrastructure.Tenancy;
using Erp.Services.HR.Domain;
using Erp.Services.HR.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Erp.Services.HR.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VacationsController : ControllerBase
{
    private readonly HRDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IConfiguration _configuration;

    public VacationsController(HRDbContext db, ICurrentUser currentUser, IConfiguration configuration)
    {
        _db = db;
        _currentUser = currentUser;
        _configuration = configuration;
    }

    public record CreateVacationRequest(Guid EmployeeId, DateTime StartDate,
        DateTime EndDate, string? Reason);
    public record DecideRequest(string? Comment);

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] Guid? employeeId,
        [FromQuery] string? status, CancellationToken ct)
    {
        var query = _db.VacationRequests.Include(v => v.Employee).AsQueryable();
        if (employeeId.HasValue) query = query.Where(v => v.EmployeeId == employeeId);
        if (!string.IsNullOrEmpty(status)) query = query.Where(v => v.Status == status);
        return Ok(await query.OrderByDescending(v => v.StartDate).Take(200).ToListAsync(ct));
    }

    /// <summary>Saldo del año: días de derecho (HR:AnnualVacationDays, def. 30) − días aprobados.</summary>
    [HttpGet("balance/{employeeId:guid}")]
    public async Task<IActionResult> Balance(Guid employeeId, [FromQuery] int? year, CancellationToken ct)
    {
        var y = year ?? DateTime.UtcNow.Year;
        var entitlement = int.TryParse(_configuration["HR:AnnualVacationDays"], out var d) ? d : 30;
        var used = await _db.VacationRequests
            .Where(v => v.EmployeeId == employeeId && v.Status == "Approved"
                        && v.StartDate.Year == y)
            .SumAsync(v => v.Days, ct);
        return Ok(new { employeeId, year = y, entitlement, used, available = entitlement - used });
    }

    /// <summary>Registra una solicitud de vacaciones validando rango y solapamiento.</summary>
    [HttpPost]
    [RequirePermission("hr.vacations.request")]
    public async Task<IActionResult> Create([FromBody] CreateVacationRequest request, CancellationToken ct)
    {
        if (!await _db.Employees.AnyAsync(e => e.Id == request.EmployeeId, ct))
            return BadRequest(new { error = "Empleado no encontrado." });

        var start = request.StartDate.Date;
        var end = request.EndDate.Date;
        if (end < start)
            return BadRequest(new { error = "La fecha fin no puede ser anterior al inicio." });

        var overlaps = await _db.VacationRequests.AnyAsync(v =>
            v.EmployeeId == request.EmployeeId && v.Status != "Rejected"
            && v.StartDate <= end && v.EndDate >= start, ct);
        if (overlaps)
            return Conflict(new { error = "El rango se solapa con otra solicitud pendiente o aprobada." });

        var vacation = new VacationRequest
        {
            EmployeeId = request.EmployeeId,
            StartDate = start,
            EndDate = end,
            Days = (end - start).Days + 1,
            Reason = request.Reason
        };
        _db.VacationRequests.Add(vacation);
        await _db.SaveChangesAsync(ct);
        return Ok(vacation);
    }

    /// <summary>Aprueba: marca los días como asistencia tipo Vacation.</summary>
    [HttpPost("{id:guid}/approve")]
    [RequirePermission("hr.vacations.approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        var vacation = await _db.VacationRequests.FindAsync([id], ct);
        if (vacation is null) return NotFound();

        var result = vacation.Approve(_currentUser.UserName ?? _currentUser.UserId);
        if (result.IsFailure) return BadRequest(new { error = result.Error.Message });

        for (var day = vacation.StartDate; day <= vacation.EndDate; day = day.AddDays(1))
        {
            var exists = await _db.Attendances.AnyAsync(a =>
                a.EmployeeId == vacation.EmployeeId && a.Date.Date == day.Date, ct);
            if (!exists)
            {
                _db.Attendances.Add(new Attendance
                {
                    EmployeeId = vacation.EmployeeId,
                    Date = day,
                    Type = "Vacation"
                });
            }
        }

        await _db.SaveChangesAsync(ct);
        return Ok(vacation);
    }

    /// <summary>Rechaza la solicitud.</summary>
    [HttpPost("{id:guid}/reject")]
    [RequirePermission("hr.vacations.approve")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken ct)
    {
        var vacation = await _db.VacationRequests.FindAsync([id], ct);
        if (vacation is null) return NotFound();

        var result = vacation.Reject(_currentUser.UserName ?? _currentUser.UserId);
        if (result.IsFailure) return BadRequest(new { error = result.Error.Message });

        await _db.SaveChangesAsync(ct);
        return Ok(vacation);
    }
}
