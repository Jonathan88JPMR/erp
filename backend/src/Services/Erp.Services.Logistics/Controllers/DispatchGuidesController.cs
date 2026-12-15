using Erp.Infrastructure.Security;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DispatchGuidesController : ControllerBase
{
    private readonly LogisticsDbContext _db;

    public DispatchGuidesController(LogisticsDbContext db) => _db = db;

    public record GuideLineRequest(Guid ProductId, decimal Quantity);
    public record CreateGuideRequest(Guid WarehouseId, string RecipientName, string RecipientTaxId,
        string DestinationAddress, string? OriginAddress, string? GuideType, string? TransportMode,
        string? VehiclePlate, string? DriverName, string? CarrierName, string? CarrierRuc,
        string? DriverLicense, string? Reference, List<GuideLineRequest> Lines);

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.DispatchGuides.Include(g => g.Lines).Include(g => g.Warehouse)
            .OrderByDescending(g => g.CreatedAtUtc).Take(100).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.DispatchGuides.Include(g => g.Lines).Include(g => g.Warehouse)
            .FirstOrDefaultAsync(g => g.Id == id, ct) is { } g ? Ok(g) : NotFound();

    [HttpPost]
    [RequirePermission("logistics.transfers.dispatch")]
    public async Task<IActionResult> Create([FromBody] CreateGuideRequest request, CancellationToken ct)
    {
        var productIds = request.Lines.Select(l => l.ProductId).ToList();
        var products = await _db.Products.Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var isCarrier = request.GuideType == "Transportista";
        var type = isCarrier ? "Transportista" : "Remitente";
        var count = await _db.DispatchGuides.CountAsync(g => g.GuideType == type, ct);
        var guide = new DispatchGuide
        {
            Number = $"{(isCarrier ? "GRT" : "GR")}-{(count + 1):D6}",
            GuideType = type,
            WarehouseId = request.WarehouseId,
            RecipientName = request.RecipientName,
            RecipientTaxId = request.RecipientTaxId,
            DestinationAddress = request.DestinationAddress,
            OriginAddress = request.OriginAddress ?? string.Empty,
            TransportMode = request.TransportMode ?? "Propio",
            VehiclePlate = request.VehiclePlate,
            DriverName = request.DriverName,
            CarrierName = request.CarrierName,
            CarrierRuc = request.CarrierRuc,
            DriverLicense = request.DriverLicense,
            Reference = request.Reference,
            Lines = request.Lines.Select(l => new DispatchGuideLine
            {
                ProductId = l.ProductId,
                Description = products.TryGetValue(l.ProductId, out var p) ? p.Name : string.Empty,
                Quantity = l.Quantity
            }).ToList()
        };
        _db.DispatchGuides.Add(guide);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = guide.Id }, guide);
    }

    [HttpPost("{id:guid}/dispatch")]
    [RequirePermission("logistics.transfers.dispatch")]
    public async Task<IActionResult> Dispatch(Guid id, CancellationToken ct)
        => await Transition(id, g => g.Dispatch(), ct);

    [HttpPost("{id:guid}/deliver")]
    [RequirePermission("logistics.transfers.dispatch")]
    public async Task<IActionResult> Deliver(Guid id, CancellationToken ct)
        => await Transition(id, g => g.Deliver(), ct);

    [HttpPost("{id:guid}/cancel")]
    [RequirePermission("logistics.transfers.dispatch")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
        => await Transition(id, g => g.Cancel(), ct);

    private async Task<IActionResult> Transition(Guid id, Action<DispatchGuide> action, CancellationToken ct)
    {
        var guide = await _db.DispatchGuides.FindAsync([id], ct);
        if (guide is null) return NotFound();
        var before = guide.Status;
        action(guide);
        if (guide.Status == before) return BadRequest(new { error = $"No se puede cambiar desde estado {before}" });
        await _db.SaveChangesAsync(ct);
        return Ok(guide);
    }
}
