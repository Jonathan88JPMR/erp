using Erp.Infrastructure.Security;
using Erp.Services.HR.Domain;
using Erp.Services.HR.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.HR.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContractsController : ControllerBase
{
    private readonly HRDbContext _db;

    public ContractsController(HRDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Contracts.Where(c => c.IsActive).ToListAsync(ct));

    [HttpPost]
    [RequirePermission("hr.contracts.create")]
    public async Task<IActionResult> Create([FromBody] Contract entity, CancellationToken ct)
    {
        if (!await _db.Employees.AnyAsync(e => e.Id == entity.EmployeeId, ct))
            return BadRequest(new { error = "Empleado no encontrado." });
        _db.Contracts.Add(entity);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetAll), new { id = entity.Id }, entity);
    }

    [HttpPost("{id:guid}/terminate")]
    [RequirePermission("hr.contracts.terminate")]
    public async Task<IActionResult> Terminate(Guid id, CancellationToken ct)
    {
        var contract = await _db.Contracts.FindAsync([id], ct);
        if (contract is null) return NotFound();
        contract.IsActive = false;
        contract.EndDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(contract);
    }
}

[ApiController]
[Route("api/[controller]")]
public class AttendancesController : ControllerBase
{
    private readonly HRDbContext _db;

    public AttendancesController(HRDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] Guid? employeeId, [FromQuery] DateTime? date, CancellationToken ct)
    {
        var query = _db.Attendances.AsQueryable();
        if (employeeId.HasValue) query = query.Where(a => a.EmployeeId == employeeId);
        if (date.HasValue) query = query.Where(a => a.Date.Date == date.Value.Date);
        return Ok(await query.OrderByDescending(a => a.Date).Take(500).ToListAsync(ct));
    }

    /// <summary>Registra marcación de entrada.</summary>
    [HttpPost("check-in")]
    [RequirePermission("hr.attendance.mark")]
    public async Task<IActionResult> CheckIn([FromBody] CheckRequest request, CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var existing = await _db.Attendances
            .FirstOrDefaultAsync(a => a.EmployeeId == request.EmployeeId && a.Date.Date == today, ct);
        if (existing is not null)
            return Conflict(new { error = "Ya registró entrada hoy." });

        _db.Attendances.Add(new Attendance
        {
            EmployeeId = request.EmployeeId,
            Date = today,
            CheckIn = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    /// <summary>Registra marcación de salida del día.</summary>
    [HttpPost("check-out")]
    [RequirePermission("hr.attendance.mark")]
    public async Task<IActionResult> CheckOut([FromBody] CheckRequest request, CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var attendance = await _db.Attendances
            .FirstOrDefaultAsync(a => a.EmployeeId == request.EmployeeId && a.Date.Date == today, ct);
        if (attendance is null)
            return NotFound(new { error = "No hay entrada registrada hoy." });

        attendance.CheckOut = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(attendance);
    }

    public record CheckRequest(Guid EmployeeId);
}
