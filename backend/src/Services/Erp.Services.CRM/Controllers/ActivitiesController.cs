using Erp.Infrastructure.Security;
using Erp.Services.CRM.Domain;
using Erp.Services.CRM.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.CRM.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ActivitiesController : ControllerBase
{
    private readonly CRMDbContext _db;

    public ActivitiesController(CRMDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool pendingOnly, CancellationToken ct)
    {
        var q = _db.Activities.AsQueryable();
        if (pendingOnly) q = q.Where(a => !a.IsDone);
        return Ok(await q.OrderBy(a => a.IsDone).ThenBy(a => a.DueAtUtc).Take(200).ToListAsync(ct));
    }

    /// <summary>Agenda de hoy: pendientes vencidas o de hoy.</summary>
    [HttpGet("today")]
    public async Task<IActionResult> Today(CancellationToken ct)
    {
        var tomorrow = DateTime.UtcNow.Date.AddDays(1);
        return Ok(await _db.Activities
            .Where(a => !a.IsDone && a.DueAtUtc < tomorrow)
            .OrderBy(a => a.DueAtUtc).Take(50).ToListAsync(ct));
    }

    [HttpPost]
    [RequirePermission("crm.customers.create")]
    public async Task<IActionResult> Create([FromBody] Activity entity, CancellationToken ct)
    {
        if (entity.CustomerId.HasValue)
            entity.CustomerName ??= (await _db.Customers.FindAsync([entity.CustomerId.Value], ct))?.Name;
        _db.Activities.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpPost("{id:guid}/done")]
    [RequirePermission("crm.customers.create")]
    public async Task<IActionResult> Done(Guid id, CancellationToken ct)
    {
        var a = await _db.Activities.FindAsync([id], ct);
        if (a is null) return NotFound();
        a.Complete();
        await _db.SaveChangesAsync(ct);
        return Ok(a);
    }
}
