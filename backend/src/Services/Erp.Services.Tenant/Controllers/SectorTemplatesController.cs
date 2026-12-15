using Erp.Services.Tenant.Domain;
using Erp.Services.Tenant.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Tenant.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SectorTemplatesController : ControllerBase
{
    private readonly TenantDbContext _db;

    public SectorTemplatesController(TenantDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.SectorTemplates.Where(t => t.IsActive).ToListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SectorTemplate template, CancellationToken ct)
    {
        _db.SectorTemplates.Add(template);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetAll), new { id = template.Id }, template);
    }

    /// <summary>Aplica la plantilla a una empresa: copia rubro, flags y esquema de campos.</summary>
    [HttpPost("{templateId:guid}/apply/{companyId:guid}")]
    public async Task<IActionResult> ApplyToCompany(Guid templateId, Guid companyId, CancellationToken ct)
    {
        var template = await _db.SectorTemplates.FindAsync([templateId], ct);
        var company = await _db.Companies.IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.Id == companyId, ct);

        if (template is null) return NotFound(new { error = "Plantilla no encontrada." });
        if (company is null) return NotFound(new { error = "Empresa no encontrada." });

        company.Sector = template.Name;
        company.FeatureFlags = template.FeatureFlags;
        company.SectorTemplateId = template.Id;
        await _db.SaveChangesAsync(ct);

        return Ok(new { company.Id, company.Sector, company.FeatureFlags });
    }
}
