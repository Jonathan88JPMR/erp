using Erp.Infrastructure.Security;
using Erp.Services.Finance.Domain;
using Erp.Services.Finance.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Finance.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProjectsController(FinanceDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await db.Projects.OrderBy(p => p.Code).Take(100).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await db.Projects.Include(p => p.Costs.OrderByDescending(c => c.Date))
            .FirstOrDefaultAsync(p => p.Id == id, ct) is { } e ? Ok(e) : NotFound();

    [HttpPost]
    [RequirePermission("finance.projects.create")]
    public async Task<IActionResult> Create([FromBody] Project entity, CancellationToken ct)
    {
        db.Projects.Add(entity);
        await db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpPost("{id:guid}/costs")]
    [RequirePermission("finance.projects.costs")]
    public async Task<IActionResult> AddCost(Guid id, [FromBody] ProjectCost cost, CancellationToken ct)
    {
        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (project is null) return NotFound();
        if (project.Status != "Active")
            return BadRequest(new { error = "El proyecto no está activo." });

        cost.ProjectId = id;
        db.ProjectCosts.Add(cost);
        await db.SaveChangesAsync(ct);
        return Ok(cost);
    }

    [HttpPost("{id:guid}/close")]
    [RequirePermission("finance.projects.close")]
    public async Task<IActionResult> Close(Guid id, CancellationToken ct)
    {
        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (project is null) return NotFound();
        var result = project.Close();
        if (result.IsFailure) return BadRequest(new { error = result.Error!.Message });
        await db.SaveChangesAsync(ct);
        return Ok(project);
    }

    /// <summary>Resumen presupuesto vs. ejecutado por proyecto.</summary>
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct)
    {
        var projects = await db.Projects.Include(p => p.Costs).ToListAsync(ct);
        return Ok(projects.Select(p => new
        {
            p.Id, p.Code, p.Name, p.Status, p.Budget,
            TotalCost = p.TotalCost,
            Remaining = p.RemainingBudget,
            ExecutedPercent = Math.Round(p.ExecutedPercent, 1)
        }));
    }
}
