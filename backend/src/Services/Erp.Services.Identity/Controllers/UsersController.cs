using Erp.Services.Identity.Domain;
using Erp.Services.Identity.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Identity.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IdentityDbContext _db;

    public UsersController(IdentityDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Users.Take(100).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.Users.FindAsync([id], ct) is { } e ? Ok(e) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ApplicationUser entity, CancellationToken ct)
    {
        _db.Users.Add(entity);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }
}
