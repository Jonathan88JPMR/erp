using Erp.Infrastructure.Security;
using Erp.Services.Systems.Domain;
using Erp.Services.Systems.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Systems.Controllers;

/// <summary>Gestión documental: subir, listar y descargar archivos por empresa.</summary>
[ApiController]
[Route("api/[controller]")]
public class DocumentsController : ControllerBase
{
    private readonly SystemsDbContext _db;

    public DocumentsController(SystemsDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? category, [FromQuery] string? entityName, CancellationToken ct)
    {
        var q = _db.Documents.AsQueryable();
        if (!string.IsNullOrEmpty(category)) q = q.Where(d => d.Category == category);
        if (!string.IsNullOrEmpty(entityName)) q = q.Where(d => d.EntityName == entityName);
        var docs = await q.OrderByDescending(d => d.CreatedAtUtc).Take(200)
            .Select(d => new
            {
                d.Id, d.Name, d.Category, d.ContentType, d.Size,
                d.EntityName, d.EntityId, d.UploadedBy, d.CreatedAtUtc
            }).ToListAsync(ct);
        return Ok(docs);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var d = await _db.Documents.FindAsync([id], ct);
        if (d is null) return NotFound();
        return File(Convert.FromBase64String(d.DataBase64), d.ContentType, d.Name);
    }

    public record UploadRequest(string Name, string Category, string ContentType,
        string DataBase64, string? EntityName, string? EntityId, string? UploadedBy);

    [HttpPost]
    [RequirePermission("systems.documents.manage")]
    public async Task<IActionResult> Upload([FromBody] UploadRequest r, CancellationToken ct)
    {
        byte[] bytes;
        try { bytes = Convert.FromBase64String(r.DataBase64); }
        catch { return BadRequest(new { error = "DataBase64 inválido." }); }
        if (bytes.Length > 10 * 1024 * 1024)
            return BadRequest(new { error = "Máximo 10 MB por documento." });

        var d = new StoredDocument
        {
            Name = r.Name, Category = r.Category, ContentType = r.ContentType,
            DataBase64 = r.DataBase64, Size = bytes.Length,
            EntityName = r.EntityName, EntityId = r.EntityId, UploadedBy = r.UploadedBy
        };
        _db.Documents.Add(d);
        await _db.SaveChangesAsync(ct);
        return Ok(new { d.Id, d.Name, d.Category, d.Size });
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("systems.documents.manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var d = await _db.Documents.FindAsync([id], ct);
        if (d is null) return NotFound();
        _db.Documents.Remove(d);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
