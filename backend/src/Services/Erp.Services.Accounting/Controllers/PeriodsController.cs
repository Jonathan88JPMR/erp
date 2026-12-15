using System.Text.RegularExpressions;
using Erp.Infrastructure.Security;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Accounting.Domain;
using Erp.Services.Accounting.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Accounting.Controllers;

[ApiController]
[Route("api/[controller]")]
public partial class PeriodsController : ControllerBase
{
    private readonly AccountingDbContext _db;
    private readonly ICurrentUser _currentUser;

    public PeriodsController(AccountingDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.AccountingPeriods.OrderByDescending(p => p.Period).ToListAsync(ct));

    public record ClosePeriodRequest(string Period);

    /// <summary>
    /// Cierra un período "yyyy-MM": exige que no queden asientos en borrador
    /// dentro del período y bloquea nuevos asientos/contabilizaciones en él.
    /// </summary>
    [HttpPost("close")]
    [RequirePermission("accounting.periods.close")]
    public async Task<IActionResult> Close([FromBody] ClosePeriodRequest request, CancellationToken ct)
    {
        if (!PeriodFormat().IsMatch(request.Period))
            return BadRequest(new { error = "Formato de período inválido (use yyyy-MM)." });

        var drafts = await _db.JournalEntries
            .CountAsync(e => e.Status == "Draft" && e.EntryDate.Year == YearOf(request.Period)
                             && e.EntryDate.Month == MonthOf(request.Period), ct);
        if (drafts > 0)
            return Conflict(new { error = $"Hay {drafts} asiento(s) en borrador en {request.Period}: contabilice o elimine antes de cerrar." });

        var period = await _db.AccountingPeriods
            .FirstOrDefaultAsync(p => p.Period == request.Period, ct);
        var isNew = period is null;
        period ??= new AccountingPeriod { Period = request.Period };

        var result = period.Close(_currentUser.UserName ?? _currentUser.UserId);
        if (result.IsFailure)
            return BadRequest(new { error = result.Error.Message });

        if (isNew)
            _db.AccountingPeriods.Add(period);
        await _db.SaveChangesAsync(ct);
        return Ok(period);
    }

    /// <summary>Reabre un período cerrado (habilita asientos en él).</summary>
    [HttpPost("{period}/reopen")]
    [RequirePermission("accounting.periods.reopen")]
    public async Task<IActionResult> Reopen(string period, CancellationToken ct)
    {
        var entity = await _db.AccountingPeriods
            .FirstOrDefaultAsync(p => p.Period == period, ct);
        if (entity is null) return NotFound();

        var result = entity.Reopen();
        if (result.IsFailure)
            return BadRequest(new { error = result.Error.Message });

        await _db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    private static int YearOf(string period) => int.Parse(period.Split('-')[0]);
    private static int MonthOf(string period) => int.Parse(period.Split('-')[1]);

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex PeriodFormat();
}
