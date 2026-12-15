using Erp.Infrastructure.Security;
using Erp.Services.Treasury.Domain;
using Erp.Services.Treasury.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Treasury.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BankAccountsController : ControllerBase
{
    private readonly TreasuryDbContext _db;

    public BankAccountsController(TreasuryDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.BankAccounts.Take(100).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.BankAccounts.FindAsync([id], ct) is { } e ? Ok(e) : NotFound();

    [HttpPost]
    [RequirePermission("treasury.banks.create")]
    public async Task<IActionResult> Create([FromBody] BankAccount entity, CancellationToken ct)
    {
        _db.BankAccounts.Add(entity);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }

    /// <summary>Registra un movimiento en la cuenta y actualiza el saldo.</summary>
    [HttpPost("{id:guid}/movements")]
    [RequirePermission("treasury.movements.create")]
    public async Task<IActionResult> AddMovement(Guid id, [FromBody] BankMovement movement, CancellationToken ct)
    {
        var account = await _db.BankAccounts.FindAsync([id], ct);
        if (account is null) return NotFound();
        if (movement.Type is not ("Credit" or "Debit"))
            return BadRequest(new { error = "Type debe ser Credit o Debit." });

        movement.BankAccountId = id;
        account.Balance += movement.Type == "Credit" ? movement.Amount : -movement.Amount;
        _db.BankMovements.Add(movement);
        await _db.SaveChangesAsync(ct);
        return Ok(account);
    }

    /// <summary>Estado de cuenta: movimientos y diferencia conciliada vs. saldo libro.</summary>
    [HttpGet("{id:guid}/statement")]
    public async Task<IActionResult> Statement(Guid id, CancellationToken ct)
    {
        var account = await _db.BankAccounts.FindAsync([id], ct);
        if (account is null) return NotFound();

        var movements = await _db.BankMovements
            .Where(m => m.BankAccountId == id)
            .OrderByDescending(m => m.Date)
            .ToListAsync(ct);

        var reconciledBalance = movements.Where(m => m.Reconciled)
            .Sum(m => m.Type == "Credit" ? m.Amount : -m.Amount);

        return Ok(new
        {
            account = new { account.Id, account.BankName, account.AccountNumber, account.Balance },
            reconciledBalance,
            unreconciledCount = movements.Count(m => !m.Reconciled),
            movements
        });
    }

    /// <summary>Marca movimientos como conciliados.</summary>
    [HttpPost("reconcile")]
    [RequirePermission("treasury.reconcile")]
    public async Task<IActionResult> Reconcile([FromBody] List<Guid> movementIds, CancellationToken ct)
    {
        var movements = await _db.BankMovements
            .Where(m => movementIds.Contains(m.Id))
            .ToListAsync(ct);
        movements.ForEach(m => m.Reconciled = true);
        await _db.SaveChangesAsync(ct);
        return Ok(new { reconciled = movements.Count });
    }
}
