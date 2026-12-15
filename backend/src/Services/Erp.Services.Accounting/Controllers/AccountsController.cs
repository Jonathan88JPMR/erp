using Erp.Infrastructure.Security;
using Erp.Services.Accounting.Domain;
using Erp.Services.Accounting.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Accounting.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountsController : ControllerBase
{
    private readonly AccountingDbContext _db;

    public AccountsController(AccountingDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Accounts.Take(100).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.Accounts.FindAsync([id], ct) is { } e ? Ok(e) : NotFound();

    [HttpPost]
    [RequirePermission("accounting.accounts.create")]
    public async Task<IActionResult> Create([FromBody] Account entity, CancellationToken ct)
    {
        _db.Accounts.Add(entity);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }
}
