using Erp.Infrastructure.Security;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SuppliersController : ControllerBase
{
    private readonly LogisticsDbContext _db;

    public SuppliersController(LogisticsDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Suppliers.OrderBy(s => s.Name).Take(200).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.Suppliers.FindAsync([id], ct) is { } s ? Ok(s) : NotFound();

    [HttpPost]
    [RequirePermission("logistics.purchases.create")]
    public async Task<IActionResult> Create([FromBody] Supplier entity, CancellationToken ct)
    {
        _db.Suppliers.Add(entity);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission("logistics.purchases.create")]
    public async Task<IActionResult> Update(Guid id, [FromBody] Supplier input, CancellationToken ct)
    {
        var s = await _db.Suppliers.FindAsync([id], ct);
        if (s is null) return NotFound();
        s.Name = input.Name;
        s.TaxId = input.TaxId;
        s.ContactName = input.ContactName;
        s.Phone = input.Phone;
        s.Email = input.Email;
        s.Address = input.Address;
        s.Currency = input.Currency;
        s.IsActive = input.IsActive;
        await _db.SaveChangesAsync(ct);
        return Ok(s);
    }
}
