using Erp.Infrastructure.Security;
using Erp.Services.Systems.Domain;
using Erp.Services.Systems.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Systems.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LegalController : ControllerBase
{
    private readonly SystemsDbContext _db;

    public LegalController(SystemsDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.LegalDocuments.OrderBy(d => d.ExpiresAtUtc).Take(200).ToListAsync(ct));

    [HttpPost]
    [RequirePermission("systems.legal.manage")]
    public async Task<IActionResult> Create([FromBody] LegalDocument entity, CancellationToken ct)
    {
        _db.LegalDocuments.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    /// <summary>Cierra o rescinde un documento vigente.</summary>
    [HttpPost("{id:guid}/close")]
    [RequirePermission("systems.legal.manage")]
    public async Task<IActionResult> Close(Guid id, [FromBody] CloseRequest request, CancellationToken ct)
    {
        var doc = await _db.LegalDocuments.FindAsync([id], ct);
        if (doc is null) return NotFound();
        doc.Close(request.Status is "Rescindido" ? "Rescindido" : "Cerrado");
        await _db.SaveChangesAsync(ct);
        return Ok(doc);
    }

    public record CloseRequest(string Status);
}
