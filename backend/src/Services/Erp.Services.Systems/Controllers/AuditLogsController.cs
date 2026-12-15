using Erp.Services.Systems.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Systems.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuditLogsController : ControllerBase
{
    private readonly SystemsDbContext _db;

    public AuditLogsController(SystemsDbContext db) => _db = db;

    /// <summary>Auditoría central con filtros por entidad, acción y rango de fechas.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? entityName,
        [FromQuery] string? action,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken ct)
    {
        var query = _db.AuditLogs.AsQueryable();
        if (!string.IsNullOrEmpty(entityName)) query = query.Where(a => a.EntityName == entityName);
        if (!string.IsNullOrEmpty(action)) query = query.Where(a => a.Action == action);
        if (from.HasValue) query = query.Where(a => a.OccurredOnUtc >= from.Value);
        if (to.HasValue) query = query.Where(a => a.OccurredOnUtc <= to.Value);

        return Ok(await query.OrderByDescending(a => a.OccurredOnUtc).Take(500).ToListAsync(ct));
    }
}
