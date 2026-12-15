using Erp.Infrastructure.Security;
using Erp.Services.Finance.Domain;
using Erp.Services.Finance.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Finance.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BudgetsController : ControllerBase
{
    private readonly FinanceDbContext _db;

    public BudgetsController(FinanceDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Budgets.Take(100).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.Budgets.FindAsync([id], ct) is { } e ? Ok(e) : NotFound();

    [HttpPost]
    [RequirePermission("finance.budgets.create")]
    public async Task<IActionResult> Create([FromBody] Budget entity, CancellationToken ct)
    {
        _db.Budgets.Add(entity);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }
}
