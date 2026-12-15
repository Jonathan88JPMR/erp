using Erp.Infrastructure.Security;
using Erp.Services.HR.Domain;
using Erp.Services.HR.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.HR.Controllers;

/// <summary>Seguridad y Salud en el Trabajo: incidentes y capacitaciones.</summary>
[ApiController]
[Route("api/[controller]")]
public class SstController : ControllerBase
{
    private readonly HRDbContext _db;

    public SstController(HRDbContext db) => _db = db;

    [HttpGet("incidents")]
    public async Task<IActionResult> GetIncidents(CancellationToken ct)
        => Ok(await _db.SafetyIncidents.OrderByDescending(i => i.OccurredAtUtc).Take(100).ToListAsync(ct));

    [HttpPost("incidents")]
    [RequirePermission("hr.sst.manage")]
    public async Task<IActionResult> CreateIncident([FromBody] SafetyIncident entity, CancellationToken ct)
    {
        _db.SafetyIncidents.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpPost("incidents/{id:guid}/investigate")]
    [RequirePermission("hr.sst.manage")]
    public async Task<IActionResult> Investigate(Guid id, CancellationToken ct)
        => await TransitionIncident(id, i => i.Investigate(), ct);

    public record CloseIncidentRequest(string? ActionsTaken);

    [HttpPost("incidents/{id:guid}/close")]
    [RequirePermission("hr.sst.manage")]
    public async Task<IActionResult> CloseIncident(Guid id, [FromBody] CloseIncidentRequest r, CancellationToken ct)
        => await TransitionIncident(id, i => i.Close(r.ActionsTaken), ct);

    private async Task<IActionResult> TransitionIncident(Guid id, Action<SafetyIncident> action, CancellationToken ct)
    {
        var e = await _db.SafetyIncidents.FindAsync([id], ct);
        if (e is null) return NotFound();
        action(e);
        await _db.SaveChangesAsync(ct);
        return Ok(e);
    }

    [HttpGet("trainings")]
    public async Task<IActionResult> GetTrainings(CancellationToken ct)
        => Ok(await _db.SafetyTrainings.OrderByDescending(t => t.ScheduledAtUtc).Take(100).ToListAsync(ct));

    [HttpPost("trainings")]
    [RequirePermission("hr.sst.manage")]
    public async Task<IActionResult> CreateTraining([FromBody] SafetyTraining entity, CancellationToken ct)
    {
        _db.SafetyTrainings.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpPost("trainings/{id:guid}/complete")]
    [RequirePermission("hr.sst.manage")]
    public async Task<IActionResult> CompleteTraining(Guid id, CancellationToken ct)
        => await TransitionTraining(id, t => t.Complete(), ct);

    [HttpPost("trainings/{id:guid}/cancel")]
    [RequirePermission("hr.sst.manage")]
    public async Task<IActionResult> CancelTraining(Guid id, CancellationToken ct)
        => await TransitionTraining(id, t => t.Cancel(), ct);

    private async Task<IActionResult> TransitionTraining(Guid id, Action<SafetyTraining> action, CancellationToken ct)
    {
        var e = await _db.SafetyTrainings.FindAsync([id], ct);
        if (e is null) return NotFound();
        action(e);
        await _db.SaveChangesAsync(ct);
        return Ok(e);
    }
}
