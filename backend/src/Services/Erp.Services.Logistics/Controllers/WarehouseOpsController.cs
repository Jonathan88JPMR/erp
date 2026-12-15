using Erp.Infrastructure.Security;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Controllers;

/// <summary>Ubicaciones (bins) por almacén.</summary>
[ApiController]
[Route("api/locations")]
public class LocationsController : ControllerBase
{
    private readonly LogisticsDbContext _db;

    public LocationsController(LogisticsDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] Guid? warehouseId, CancellationToken ct)
    {
        var q = _db.Locations.Include(l => l.Warehouse).AsQueryable();
        if (warehouseId.HasValue) q = q.Where(l => l.WarehouseId == warehouseId);
        return Ok(await q.OrderBy(l => l.Code).Take(500).ToListAsync(ct));
    }

    [HttpPost]
    [RequirePermission("logistics.stock.adjust")]
    public async Task<IActionResult> Create([FromBody] Location entity, CancellationToken ct)
    {
        _db.Locations.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }
}

/// <summary>Activos fijos y órdenes de mantenimiento (CMMS básico).</summary>
[ApiController]
[Route("api/maintenance")]
public class MaintenanceController : ControllerBase
{
    private readonly LogisticsDbContext _db;

    public MaintenanceController(LogisticsDbContext db) => _db = db;

    [HttpGet("assets")]
    public async Task<IActionResult> GetAssets(CancellationToken ct)
        => Ok(await _db.Assets.Include(a => a.Warehouse).OrderBy(a => a.Code).Take(500).ToListAsync(ct));

    [HttpPost("assets")]
    [RequirePermission("logistics.stock.adjust")]
    public async Task<IActionResult> CreateAsset([FromBody] Asset entity, CancellationToken ct)
    {
        _db.Assets.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders(CancellationToken ct)
        => Ok(await _db.MaintenanceOrders.Include(o => o.Asset)
            .OrderByDescending(o => o.CreatedAtUtc).Take(200).ToListAsync(ct));

    public record CreateOrderRequest(Guid AssetId, string Type, string Description,
        DateTime ScheduledAtUtc, string? Technician);

    [HttpPost("orders")]
    [RequirePermission("logistics.stock.adjust")]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest r, CancellationToken ct)
    {
        var asset = await _db.Assets.FindAsync([r.AssetId], ct);
        if (asset is null) return NotFound();
        var count = await _db.MaintenanceOrders.CountAsync(ct);
        var order = new MaintenanceOrder
        {
            Number = $"OM-{(count + 1):D6}",
            AssetId = r.AssetId,
            Type = r.Type == "Correctivo" ? "Correctivo" : "Preventivo",
            Description = r.Description,
            ScheduledAtUtc = r.ScheduledAtUtc,
            Technician = r.Technician
        };
        asset.Status = "InMaintenance";
        _db.MaintenanceOrders.Add(order);
        await _db.SaveChangesAsync(ct);
        return Ok(order);
    }

    [HttpPost("orders/{id:guid}/start")]
    [RequirePermission("logistics.stock.adjust")]
    public async Task<IActionResult> Start(Guid id, CancellationToken ct)
        => await Transition(id, o => o.Start(), ct);

    public record CompleteRequest(decimal Cost);

    /// <summary>Completa la orden y reactiva el activo.</summary>
    [HttpPost("orders/{id:guid}/complete")]
    [RequirePermission("logistics.stock.adjust")]
    public async Task<IActionResult> Complete(Guid id, [FromBody] CompleteRequest r, CancellationToken ct)
    {
        var o = await _db.MaintenanceOrders.Include(x => x.Asset).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (o is null) return NotFound();
        o.Complete(r.Cost);
        if (o.Asset is not null) o.Asset.Status = "Active";
        await _db.SaveChangesAsync(ct);
        return Ok(o);
    }

    [HttpPost("orders/{id:guid}/cancel")]
    [RequirePermission("logistics.stock.adjust")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
        => await Transition(id, o => o.Cancel(), ct);

    private async Task<IActionResult> Transition(Guid id, Action<MaintenanceOrder> action, CancellationToken ct)
    {
        var o = await _db.MaintenanceOrders.FindAsync([id], ct);
        if (o is null) return NotFound();
        action(o);
        await _db.SaveChangesAsync(ct);
        return Ok(o);
    }
}
