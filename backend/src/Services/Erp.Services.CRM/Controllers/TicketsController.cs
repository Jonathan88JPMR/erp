using Erp.Infrastructure.Security;
using Erp.Services.CRM.Domain;
using Erp.Services.CRM.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.CRM.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TicketsController : ControllerBase
{
    private readonly CRMDbContext _db;

    public TicketsController(CRMDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, CancellationToken ct)
    {
        var q = _db.Tickets.AsQueryable();
        if (!string.IsNullOrEmpty(status)) q = q.Where(t => t.Status == status);
        return Ok(await q.OrderByDescending(t => t.CreatedAtUtc).Take(200).ToListAsync(ct));
    }

    public record CreateRequest(string Subject, string? Description, Guid? CustomerId, string? CustomerName, string? Priority);
    public record AssignRequest(string? Agent);
    public record ResolveRequest(string? Resolution);

    [HttpPost]
    [RequirePermission("crm.customers.create")]
    public async Task<IActionResult> Create([FromBody] CreateRequest request, CancellationToken ct)
    {
        var count = await _db.Tickets.CountAsync(ct);
        var customerName = request.CustomerName;
        if (request.CustomerId.HasValue && customerName is null)
            customerName = (await _db.Customers.FindAsync([request.CustomerId.Value], ct))?.Name;

        var ticket = new Ticket
        {
            Number = $"TCK-{(count + 1):D6}",
            Subject = request.Subject,
            Description = request.Description,
            CustomerId = request.CustomerId,
            CustomerName = customerName,
            Priority = request.Priority is "Baja" or "Alta" ? request.Priority : "Media"
        };
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync(ct);
        return Ok(ticket);
    }

    [HttpPost("{id:guid}/assign")]
    [RequirePermission("crm.customers.create")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignRequest r, CancellationToken ct)
        => await Transition(id, t => t.Assign(r.Agent), ct);

    [HttpPost("{id:guid}/resolve")]
    [RequirePermission("crm.customers.create")]
    public async Task<IActionResult> Resolve(Guid id, [FromBody] ResolveRequest r, CancellationToken ct)
        => await Transition(id, t => t.Resolve(r.Resolution), ct);

    [HttpPost("{id:guid}/close")]
    [RequirePermission("crm.customers.create")]
    public async Task<IActionResult> Close(Guid id, CancellationToken ct)
        => await Transition(id, t => t.Close(), ct);

    private async Task<IActionResult> Transition(Guid id, Action<Ticket> action, CancellationToken ct)
    {
        var t = await _db.Tickets.FindAsync([id], ct);
        if (t is null) return NotFound();
        action(t);
        await _db.SaveChangesAsync(ct);
        return Ok(t);
    }
}
