using Erp.Infrastructure.Security;
using Erp.Services.Finance.Domain;
using Erp.Services.Finance.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Finance.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExchangeRatesController : ControllerBase
{
    private readonly FinanceDbContext _db;

    public ExchangeRatesController(FinanceDbContext db) => _db = db;

    /// <summary>Tipos de cambio vigentes (último por par de monedas).</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.ExchangeRates
            .GroupBy(r => new { r.FromCurrency, r.ToCurrency })
            .Select(g => g.OrderByDescending(r => r.Date).First())
            .ToListAsync(ct));

    /// <summary>Convierte un monto usando el último tipo de cambio registrado.</summary>
    [HttpGet("convert")]
    public async Task<IActionResult> Convert(
        [FromQuery] decimal amount, [FromQuery] string from, [FromQuery] string to, CancellationToken ct)
    {
        var rate = await _db.ExchangeRates
            .Where(r => r.FromCurrency == from && r.ToCurrency == to)
            .OrderByDescending(r => r.Date)
            .FirstOrDefaultAsync(ct);
        if (rate is null)
            return NotFound(new { error = $"No hay tipo de cambio {from}→{to}." });

        return Ok(new { amount, from, to, rate = rate.Rate, converted = amount * rate.Rate });
    }

    [HttpPost]
    [RequirePermission("finance.exchangerates.create")]
    public async Task<IActionResult> Create([FromBody] ExchangeRate rate, CancellationToken ct)
    {
        _db.ExchangeRates.Add(rate);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetAll), new { id = rate.Id }, rate);
    }
}
