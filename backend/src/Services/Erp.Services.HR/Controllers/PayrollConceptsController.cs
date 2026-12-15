using Erp.Infrastructure.Security;
using Erp.Services.HR.Domain;
using Erp.Services.HR.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.HR.Controllers;

/// <summary>Conceptos de planilla configurables por empresa/país (AFP, ONP, EsSalud…).</summary>
[ApiController]
[Route("api/[controller]")]
public class PayrollConceptsController : ControllerBase
{
    private readonly HRDbContext _db;

    public PayrollConceptsController(HRDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool? activeOnly, CancellationToken ct)
    {
        var query = _db.PayrollConcepts.AsQueryable();
        if (activeOnly == true) query = query.Where(c => c.IsActive);
        return Ok(await query.OrderBy(c => c.Name).ToListAsync(ct));
    }

    [HttpPost]
    [RequirePermission("hr.concepts.manage")]
    public async Task<IActionResult> Create([FromBody] PayrollConcept concept, CancellationToken ct)
    {
        if (concept.Kind is not ("Ingreso" or "Descuento" or "Aporte"))
            return BadRequest(new { error = "Kind debe ser Ingreso, Descuento o Aporte." });
        if (concept.Calculation is not ("Percent" or "Fixed"))
            return BadRequest(new { error = "Calculation debe ser Percent o Fixed." });

        _db.PayrollConcepts.Add(concept);
        await _db.SaveChangesAsync(ct);
        return Ok(concept);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission("hr.concepts.manage")]
    public async Task<IActionResult> Update(Guid id, [FromBody] PayrollConcept request, CancellationToken ct)
    {
        var concept = await _db.PayrollConcepts.FindAsync([id], ct);
        if (concept is null) return NotFound();

        concept.Name = request.Name;
        concept.Kind = request.Kind;
        concept.Calculation = request.Calculation;
        concept.Value = request.Value;
        concept.Country = request.Country;
        concept.IsActive = request.IsActive;
        await _db.SaveChangesAsync(ct);
        return Ok(concept);
    }
}
