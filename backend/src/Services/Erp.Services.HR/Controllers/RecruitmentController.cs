using Erp.Infrastructure.Security;
using Erp.Services.HR.Domain;
using Erp.Services.HR.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.HR.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecruitmentController : ControllerBase
{
    private readonly HRDbContext _db;

    public RecruitmentController(HRDbContext db) => _db = db;

    [HttpGet("openings")]
    public async Task<IActionResult> GetOpenings(CancellationToken ct)
        => Ok(await _db.JobOpenings.OrderByDescending(o => o.CreatedAtUtc).Take(100).ToListAsync(ct));

    [HttpPost("openings")]
    [RequirePermission("hr.employees.create")]
    public async Task<IActionResult> CreateOpening([FromBody] JobOpening entity, CancellationToken ct)
    {
        _db.JobOpenings.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpPost("openings/{id:guid}/close")]
    [RequirePermission("hr.employees.create")]
    public async Task<IActionResult> CloseOpening(Guid id, CancellationToken ct)
    {
        var o = await _db.JobOpenings.FindAsync([id], ct);
        if (o is null) return NotFound();
        o.Status = "Closed";
        await _db.SaveChangesAsync(ct);
        return Ok(o);
    }

    [HttpGet("candidates")]
    public async Task<IActionResult> GetCandidates([FromQuery] Guid? openingId, CancellationToken ct)
    {
        var q = _db.Candidates.Include(c => c.JobOpening).AsQueryable();
        if (openingId.HasValue) q = q.Where(c => c.JobOpeningId == openingId);
        return Ok(await q.OrderByDescending(c => c.CreatedAtUtc).Take(200).ToListAsync(ct));
    }

    [HttpPost("candidates")]
    [RequirePermission("hr.employees.create")]
    public async Task<IActionResult> CreateCandidate([FromBody] Candidate entity, CancellationToken ct)
    {
        _db.Candidates.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    public record StageRequest(string Stage);

    /// <summary>Mueve el candidato de etapa (Applied → Screening → Interview → Offer → Hired/Rejected).</summary>
    [HttpPost("candidates/{id:guid}/stage")]
    [RequirePermission("hr.employees.create")]
    public async Task<IActionResult> MoveStage(Guid id, [FromBody] StageRequest r, CancellationToken ct)
    {
        var valid = new[] { "Applied", "Screening", "Interview", "Offer", "Hired", "Rejected" };
        if (!valid.Contains(r.Stage)) return BadRequest(new { error = "Etapa inválida." });
        var c = await _db.Candidates.FindAsync([id], ct);
        if (c is null) return NotFound();
        c.MoveTo(r.Stage);
        await _db.SaveChangesAsync(ct);
        return Ok(c);
    }
}
