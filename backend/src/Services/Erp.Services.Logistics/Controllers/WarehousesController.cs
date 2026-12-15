using Erp.Infrastructure.Security;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WarehousesController : ControllerBase
{
    private readonly LogisticsDbContext _db;

    public WarehousesController(LogisticsDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Warehouses.Where(w => w.IsActive).ToListAsync(ct));

    [HttpPost]
    [RequirePermission("logistics.warehouses.create")]
    public async Task<IActionResult> Create([FromBody] Warehouse entity, CancellationToken ct)
    {
        _db.Warehouses.Add(entity);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetAll), new { id = entity.Id }, entity);
    }
}
