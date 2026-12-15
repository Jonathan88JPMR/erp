using Erp.Infrastructure.Security;
using Erp.Services.Identity.Domain;
using Erp.Services.Identity.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Identity.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RolesController : ControllerBase
{
    private readonly IdentityDbContext _db;

    public RolesController(IdentityDbContext db) => _db = db;

    public record RoleDto(Guid Id, string Name, string Description, List<string> Permissions);
    public record RoleRequest(string Name, string Description, List<string>? Permissions);

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Roles
            .Select(r => new RoleDto(r.Id, r.Name, r.Description,
                _db.RolePermissions.Where(p => p.RoleId == r.Id).Select(p => p.Code).ToList()))
            .ToListAsync(ct));

    [HttpPost]
    [RequirePermission("identity.roles.manage")]
    public async Task<IActionResult> Create([FromBody] RoleRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { error = "Name es obligatorio." });

        var role = new Role { Name = request.Name, Description = request.Description };
        _db.Roles.Add(role);
        await _db.SaveChangesAsync(ct);

        foreach (var code in request.Permissions?.Distinct() ?? [])
            _db.RolePermissions.Add(new RolePermission { RoleId = role.Id, Code = code });
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetAll), new RoleDto(role.Id, role.Name, role.Description, request.Permissions ?? []));
    }

    [HttpPut("{id:guid}")]
    [RequirePermission("identity.roles.manage")]
    public async Task<IActionResult> Update(Guid id, [FromBody] RoleRequest request, CancellationToken ct)
    {
        var role = await _db.Roles.FindAsync([id], ct);
        if (role is null) return NotFound();

        role.Name = request.Name;
        role.Description = request.Description;

        if (request.Permissions is not null)
        {
            _db.RolePermissions.RemoveRange(_db.RolePermissions.Where(p => p.RoleId == id));
            foreach (var code in request.Permissions.Distinct())
                _db.RolePermissions.Add(new RolePermission { RoleId = id, Code = code });
        }

        await _db.SaveChangesAsync(ct);
        return Ok(new RoleDto(role.Id, role.Name, role.Description,
            await _db.RolePermissions.Where(p => p.RoleId == id).Select(p => p.Code).ToListAsync(ct)));
    }
}
