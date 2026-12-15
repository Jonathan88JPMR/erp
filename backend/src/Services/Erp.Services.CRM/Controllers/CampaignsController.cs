using Erp.Infrastructure.Security;
using Erp.Services.CRM.Domain;
using Erp.Services.CRM.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.CRM.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CampaignsController : ControllerBase
{
    private readonly CRMDbContext _db;

    public CampaignsController(CRMDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Campaigns.OrderByDescending(c => c.CreatedAtUtc).Take(100).ToListAsync(ct));

    [HttpPost]
    [RequirePermission("crm.customers.create")]
    public async Task<IActionResult> Create([FromBody] Campaign entity, CancellationToken ct)
    {
        _db.Campaigns.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    /// <summary>"Envía" la campaña: cuenta los clientes del segmento y la marca como enviada.</summary>
    [HttpPost("{id:guid}/send")]
    [RequirePermission("crm.customers.create")]
    public async Task<IActionResult> Send(Guid id, CancellationToken ct)
    {
        var c = await _db.Campaigns.FindAsync([id], ct);
        if (c is null) return NotFound();
        if (c.Status != "Draft") return BadRequest(new { error = "La campaña ya fue enviada." });

        var q = _db.Customers.AsQueryable();
        q = c.Audience switch
        {
            "Leads" => q.Where(x => x.Stage == "Lead"),
            "Prospects" => q.Where(x => x.Stage == "Prospect"),
            "Clients" => q.Where(x => x.Stage == "Client"),
            _ => q
        };
        c.Send(await q.CountAsync(ct));
        await _db.SaveChangesAsync(ct);
        return Ok(c);
    }

    [HttpPost("{id:guid}/finish")]
    [RequirePermission("crm.customers.create")]
    public async Task<IActionResult> Finish(Guid id, CancellationToken ct)
    {
        var c = await _db.Campaigns.FindAsync([id], ct);
        if (c is null) return NotFound();
        c.Finish();
        await _db.SaveChangesAsync(ct);
        return Ok(c);
    }
}
