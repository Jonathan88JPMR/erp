using Erp.Infrastructure.Security;
using Erp.Services.Tenant.Domain;
using Erp.Services.Tenant.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Tenant.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomFieldsController(TenantDbContext db) : ControllerBase
{
    /// <summary>Definiciones de campos personalizados, opcionalmente por entidad.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? entity, CancellationToken ct)
    {
        var query = db.CustomFieldDefinitions.AsQueryable();
        if (!string.IsNullOrEmpty(entity))
            query = query.Where(f => f.EntityName == entity);
        return Ok(await query.OrderBy(f => f.EntityName).ThenBy(f => f.FieldName).ToListAsync(ct));
    }

    [HttpPost]
    [RequirePermission("tenant.customfields.create")]
    public async Task<IActionResult> Create([FromBody] CustomFieldDefinition entity, CancellationToken ct)
    {
        db.CustomFieldDefinitions.Add(entity);
        await db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("tenant.customfields.delete")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var entity = await db.CustomFieldDefinitions.FindAsync([id], ct);
        if (entity is null) return NotFound();
        db.CustomFieldDefinitions.Remove(entity);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
