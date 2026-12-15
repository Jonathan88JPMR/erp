using Erp.Infrastructure.Security;
using Erp.Services.Systems.Domain;
using Erp.Services.Systems.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Systems.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApprovalsController(SystemsDbContext db, IPublishEndpoint bus) : ControllerBase
{
    public record DecideRequest(bool Approved, string? Comment, string? DecidedBy);

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, CancellationToken ct)
    {
        var query = db.ApprovalRequests.AsQueryable();
        if (!string.IsNullOrEmpty(status))
            query = query.Where(r => r.Status == status);
        return Ok(await query.OrderByDescending(r => r.CreatedAtUtc).Take(200).ToListAsync(ct));
    }

    /// <summary>Reglas de aprobación del tenant.</summary>
    [HttpGet("rules")]
    public async Task<IActionResult> GetRules(CancellationToken ct)
        => Ok(await db.ApprovalRules.OrderBy(r => r.EntityType).ToListAsync(ct));

    [HttpPost("rules")]
    [RequirePermission("systems.approvals.rules")]
    public async Task<IActionResult> CreateRule([FromBody] ApprovalRule rule, CancellationToken ct)
    {
        db.ApprovalRules.Add(rule);
        await db.SaveChangesAsync(ct);
        return Ok(rule);
    }

    /// <summary>Decide una solicitud pendiente y publica ApprovalDecided al servicio origen.</summary>
    [HttpPost("{id:guid}/decide")]
    [RequirePermission("systems.approvals.decide")]
    public async Task<IActionResult> Decide(Guid id, [FromBody] DecideRequest request, CancellationToken ct)
    {
        var approval = await db.ApprovalRequests.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (approval is null) return NotFound();
        if (approval.Status != "Pending")
            return BadRequest(new { error = $"La solicitud ya fue decidida ({approval.Status})." });

        approval.Status = request.Approved ? "Approved" : "Rejected";
        approval.DecidedBy = request.DecidedBy;
        approval.Comment = request.Comment;
        approval.DecidedAtUtc = DateTime.UtcNow;

        await bus.Publish(new ApprovalDecided
        {
            TenantId = approval.TenantId,
            SourceService = approval.SourceService,
            EntityType = approval.EntityType,
            EntityId = approval.EntityId,
            Approved = request.Approved,
            DecidedBy = request.DecidedBy,
            Comment = request.Comment
        }, ct);

        await db.SaveChangesAsync(ct);
        return Ok(approval);
    }
}
