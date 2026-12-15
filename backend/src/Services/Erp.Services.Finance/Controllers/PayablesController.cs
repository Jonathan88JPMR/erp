using Erp.Infrastructure.Security;
using Erp.Services.Finance.Domain;
using Erp.Services.Finance.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Finance.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PayablesController : ControllerBase
{
    private readonly FinanceDbContext _db;

    public PayablesController(FinanceDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, CancellationToken ct)
    {
        var query = _db.Payables.AsQueryable();
        if (!string.IsNullOrEmpty(status))
            query = query.Where(p => p.Status == status);
        return Ok(await query.OrderBy(p => p.DueDate).Take(200).ToListAsync(ct));
    }

    [HttpPost]
    [RequirePermission("finance.payables.create")]
    public async Task<IActionResult> Create([FromBody] Payable payable, CancellationToken ct)
    {
        _db.Payables.Add(payable);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetAll), new { id = payable.Id }, payable);
    }

    /// <summary>Marca la CxP como pagada.</summary>
    [HttpPost("{id:guid}/pay")]
    [RequirePermission("finance.payables.pay")]
    public async Task<IActionResult> Pay(Guid id, CancellationToken ct)
    {
        var payable = await _db.Payables.FindAsync([id], ct);
        if (payable is null) return NotFound();
        payable.PaidAmount = payable.Amount;
        payable.Status = "Paid";
        await _db.SaveChangesAsync(ct);
        return Ok(payable);
    }

    /// <summary>CxP con detracción pendiente de depósito (SPOT).</summary>
    [HttpGet("detractions")]
    public async Task<IActionResult> Detractions(CancellationToken ct)
        => Ok(await _db.Payables
            .Where(p => p.DetractionRate > 0)
            .OrderBy(p => p.DueDate).Take(200).ToListAsync(ct));

    public record DetractionRequest(decimal Rate, string? Constancia);

    /// <summary>Registra la constancia de depósito de la detracción.</summary>
    [HttpPost("{id:guid}/detraction")]
    [RequirePermission("finance.payables.create")]
    public async Task<IActionResult> SetDetraction(Guid id, [FromBody] DetractionRequest r, CancellationToken ct)
    {
        var payable = await _db.Payables.FindAsync([id], ct);
        if (payable is null) return NotFound();
        payable.DetractionRate = Math.Clamp(r.Rate, 0, 100);
        payable.DetractionConstancia = r.Constancia;
        await _db.SaveChangesAsync(ct);
        return Ok(payable);
    }
}
