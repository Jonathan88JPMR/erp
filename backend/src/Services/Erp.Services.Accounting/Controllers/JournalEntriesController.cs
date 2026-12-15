using Erp.Infrastructure.Security;
using Erp.Services.Accounting.Domain;
using Erp.Services.Accounting.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Accounting.Controllers;

[ApiController]
[Route("api/[controller]")]
public class JournalEntriesController : ControllerBase
{
    private readonly AccountingDbContext _db;

    public JournalEntriesController(AccountingDbContext db) => _db = db;

    public record CreateJournalEntryRequest(string Description, DateTime? EntryDate,
        List<JournalLineRequest> Lines);
    public record JournalLineRequest(string AccountCode, string? AccountName,
        decimal Debit, decimal Credit, string? Description);

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, [FromQuery] Guid? branchId, CancellationToken ct)
    {
        var query = _db.JournalEntries.Include(e => e.Lines).AsQueryable();
        if (!string.IsNullOrEmpty(status))
            query = query.Where(e => e.Status == status);
        if (branchId.HasValue)
            query = query.Where(e => e.BranchId == branchId);
        return Ok(await query.OrderByDescending(e => e.EntryDate).Take(100).ToListAsync(ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.JournalEntries.Include(e => e.Lines)
            .FirstOrDefaultAsync(e => e.Id == id, ct) is { } e ? Ok(e) : NotFound();

    /// <summary>Crea un asiento en borrador validando la doble partida.</summary>
    [HttpPost]
    [RequirePermission("accounting.journal.create")]
    public async Task<IActionResult> Create([FromBody] CreateJournalEntryRequest request, CancellationToken ct)
    {
        if (request.Lines.Count < 2)
            return BadRequest(new { error = "Un asiento requiere al menos 2 líneas." });

        var entryDate = request.EntryDate ?? DateTime.UtcNow;
        if (await IsPeriodClosedAsync(entryDate, ct))
            return Conflict(new { error = $"El período {entryDate:yyyy-MM} está cerrado." });

        var count = await _db.JournalEntries.CountAsync(ct);
        var entry = new JournalEntry
        {
            Number = $"JE-{(count + 1):D6}",
            EntryDate = entryDate,
            Description = request.Description,
            SourceEvent = "Manual",
            Lines = request.Lines.Select(l => new JournalLine
            {
                AccountCode = l.AccountCode,
                AccountName = l.AccountName,
                Debit = l.Debit,
                Credit = l.Credit,
                Description = l.Description
            }).ToList()
        };

        if (!entry.IsBalanced)
            return BadRequest(new { error = $"El asiento no cuadra: Debe {entry.TotalDebit} ≠ Haber {entry.TotalCredit}." });

        _db.JournalEntries.Add(entry);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entry.Id }, entry);
    }

    /// <summary>Contabiliza un asiento borrador (publica JournalEntryPosted).</summary>
    [HttpPost("{id:guid}/post")]
    [RequirePermission("accounting.journal.post")]
    public async Task<IActionResult> Post(Guid id, CancellationToken ct)
    {
        var entry = await _db.JournalEntries.Include(e => e.Lines)
            .FirstOrDefaultAsync(e => e.Id == id, ct);
        if (entry is null) return NotFound();

        if (await IsPeriodClosedAsync(entry.EntryDate, ct))
            return Conflict(new { error = $"El período {entry.EntryDate:yyyy-MM} está cerrado." });

        var result = entry.Post();
        if (result.IsFailure)
            return BadRequest(new { error = result.Error.Message });

        await _db.SaveChangesAsync(ct);
        return Ok(entry);
    }

    private async Task<bool> IsPeriodClosedAsync(DateTime date, CancellationToken ct)
        => await _db.AccountingPeriods
            .AnyAsync(p => p.Status == "Closed"
                && p.Period == AccountingPeriod.Of(date), ct);
}
