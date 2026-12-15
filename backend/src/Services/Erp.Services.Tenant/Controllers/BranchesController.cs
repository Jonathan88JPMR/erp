using Erp.Services.Tenant.Domain;
using Erp.Services.Tenant.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Tenant.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BranchesController : ControllerBase
{
    private readonly TenantDbContext _db;

    public BranchesController(TenantDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Branches.Take(100).ToListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Branch entity, CancellationToken ct)
    {
        _db.Branches.Add(entity);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetAll), new { id = entity.Id }, entity);
    }
}
