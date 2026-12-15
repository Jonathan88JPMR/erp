using Erp.Infrastructure.Security;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly LogisticsDbContext _db;

    public ProductsController(LogisticsDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Products.Take(100).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.Products.FindAsync([id], ct) is { } e ? Ok(e) : NotFound();

    [HttpPost]
    [RequirePermission("logistics.products.create")]
    public async Task<IActionResult> Create([FromBody] Product entity, CancellationToken ct)
    {
        _db.Products.Add(entity);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }
}
