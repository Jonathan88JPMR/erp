using Erp.Infrastructure.Security;
using Erp.Services.CRM.Domain;
using Erp.Services.CRM.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.CRM.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PropertiesController : ControllerBase
{
    private readonly CRMDbContext _db;

    public PropertiesController(CRMDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, CancellationToken ct)
    {
        var query = _db.Properties.AsQueryable();
        if (!string.IsNullOrEmpty(status))
            query = query.Where(p => p.Status == status);
        return Ok(await query.OrderByDescending(p => p.CreatedAtUtc).Take(200).ToListAsync(ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.Properties.FindAsync([id], ct) is { } p ? Ok(p) : NotFound();

    [HttpPost]
    [RequirePermission("crm.properties.create")]
    public async Task<IActionResult> Create([FromBody] Property property, CancellationToken ct)
    {
        _db.Properties.Add(property);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = property.Id }, property);
    }

    /// <summary>Cambia el estado: Available → Reserved → Sold.</summary>
    [HttpPost("{id:guid}/status")]
    [RequirePermission("crm.properties.status")]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] StatusRequest request, CancellationToken ct)
    {
        var property = await _db.Properties.FindAsync([id], ct);
        if (property is null) return NotFound();
        if (request.Status is not ("Available" or "Reserved" or "Sold"))
            return BadRequest(new { error = "Estado inválido (Available, Reserved, Sold)." });
        property.Status = request.Status;
        await _db.SaveChangesAsync(ct);
        return Ok(property);
    }

    public record StatusRequest(string Status);
}
