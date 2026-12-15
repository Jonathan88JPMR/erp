using Erp.Infrastructure.Security;
using Erp.Services.HR.Domain;
using Erp.Services.HR.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.HR.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PerformanceReviewsController : ControllerBase
{
    private readonly HRDbContext _db;

    public PerformanceReviewsController(HRDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.PerformanceReviews.Include(r => r.Employee)
            .OrderByDescending(r => r.CreatedAtUtc).Take(200).ToListAsync(ct));

    [HttpPost]
    [RequirePermission("hr.employees.create")]
    public async Task<IActionResult> Create([FromBody] PerformanceReview entity, CancellationToken ct)
    {
        entity.Score = Math.Clamp(entity.Score, 0, 100);
        _db.PerformanceReviews.Add(entity);
        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpPost("{id:guid}/approve")]
    [RequirePermission("hr.employees.create")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        var r = await _db.PerformanceReviews.FindAsync([id], ct);
        if (r is null) return NotFound();
        r.Approve();
        await _db.SaveChangesAsync(ct);
        return Ok(r);
    }
}
