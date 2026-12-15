using Erp.Infrastructure.Security;
using Erp.Services.CRM.Domain;
using Erp.Services.CRM.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.CRM.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OpportunitiesController : ControllerBase
{
    private readonly CRMDbContext _db;

    public OpportunitiesController(CRMDbContext db) => _db = db;

    public record CreateOpportunityRequest(string Title, Guid CustomerId, Guid? PropertyId,
        decimal Amount, string? Currency, DateTime? ExpectedCloseDate);
    public record ChangeStageRequest(string Stage);

    /// <summary>Pipeline agrupado por etapa.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Opportunities
            .Include(o => o.Customer)
            .Include(o => o.Property)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(200).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.Opportunities.Include(o => o.Customer).Include(o => o.Property)
            .FirstOrDefaultAsync(o => o.Id == id, ct) is { } o ? Ok(o) : NotFound();

    [HttpPost]
    [RequirePermission("crm.opportunities.create")]
    public async Task<IActionResult> Create([FromBody] CreateOpportunityRequest request, CancellationToken ct)
    {
        if (!await _db.Customers.AnyAsync(c => c.Id == request.CustomerId, ct))
            return BadRequest(new { error = "Cliente no encontrado." });

        var opportunity = new Opportunity
        {
            Title = request.Title,
            CustomerId = request.CustomerId,
            PropertyId = request.PropertyId,
            Amount = request.Amount,
            Currency = request.Currency ?? "USD",
            ExpectedCloseDate = request.ExpectedCloseDate
        };

        _db.Opportunities.Add(opportunity);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = opportunity.Id }, opportunity);
    }

    /// <summary>Cambia de etapa. Al ganarla publica OpportunityWon → Finanzas crea la CxC.</summary>
    [HttpPost("{id:guid}/stage")]
    [RequirePermission("crm.opportunities.stage")]
    public async Task<IActionResult> ChangeStage(Guid id, [FromBody] ChangeStageRequest request, CancellationToken ct)
    {
        var opportunity = await _db.Opportunities.Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == id, ct);
        if (opportunity is null) return NotFound();

        var result = opportunity.ChangeStage(request.Stage);
        if (result.IsFailure)
            return BadRequest(new { error = result.Error.Message });

        await _db.SaveChangesAsync(ct);
        return Ok(opportunity);
    }
}
