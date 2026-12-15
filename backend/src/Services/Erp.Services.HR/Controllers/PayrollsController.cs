using Erp.Infrastructure.Security;
using Erp.Services.HR.Domain;
using Erp.Services.HR.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Erp.Services.HR.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PayrollsController : ControllerBase
{
    private readonly HRDbContext _db;
    private readonly IConfiguration _configuration;

    public PayrollsController(HRDbContext db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    public record CreatePayrollRequest(string Period,
        List<PayrollLineRequest> Lines);
    public record PayrollLineRequest(Guid EmployeeId, string Concept, decimal Amount);

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Payrolls.Include(p => p.Lines)
            .OrderByDescending(p => p.Period).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.Payrolls.Include(p => p.Lines)
            .FirstOrDefaultAsync(p => p.Id == id, ct) is { } p ? Ok(p) : NotFound();

    /// <summary>Crea una planilla abierta con sus líneas.</summary>
    [HttpPost]
    [RequirePermission("hr.payroll.create")]
    public async Task<IActionResult> Create([FromBody] CreatePayrollRequest request, CancellationToken ct)
    {
        if (await _db.Payrolls.AnyAsync(p => p.Period == request.Period, ct))
            return Conflict(new { error = $"Ya existe una planilla para el período {request.Period}." });

        var payroll = new Payroll
        {
            Period = request.Period,
            Lines = request.Lines.Select(l => new PayrollLine
            {
                EmployeeId = l.EmployeeId,
                Concept = l.Concept,
                Amount = l.Amount
            }).ToList()
        };
        _db.Payrolls.Add(payroll);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = payroll.Id }, payroll);
    }

    /// <summary>
    /// Genera líneas desde los contratos activos: sueldo base + descuentos,
    /// aportes e ingresos configurados en PayrollConcept (percentual sobre el
    /// sueldo o monto fijo). Los conceptos con Country solo aplican si
    /// coinciden con HR:Country (vacío = todos).
    /// </summary>
    [HttpPost("{id:guid}/generate")]
    [RequirePermission("hr.payroll.generate")]
    public async Task<IActionResult> Generate(Guid id, CancellationToken ct)
    {
        var payroll = await _db.Payrolls.Include(p => p.Lines)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
        if (payroll is null) return NotFound();
        if (payroll.Status != "Open")
            return BadRequest(new { error = "La planilla está cerrada." });

        var country = _configuration["HR:Country"];
        var concepts = await _db.PayrollConcepts
            .Where(c => c.IsActive && (c.Country == null || c.Country == "" || c.Country == country))
            .ToListAsync(ct);

        var contracts = await _db.Contracts.Where(c => c.IsActive).ToListAsync(ct);
        foreach (var contract in contracts)
        {
            if (!payroll.Lines.Any(l => l.EmployeeId == contract.EmployeeId && l.Concept == "Sueldo"))
            {
                _db.PayrollLines.Add(new PayrollLine
                {
                    PayrollId = payroll.Id,
                    EmployeeId = contract.EmployeeId,
                    Concept = "Sueldo",
                    Amount = contract.Salary
                });
            }

            foreach (var concept in concepts)
            {
                if (payroll.Lines.Any(l => l.EmployeeId == contract.EmployeeId && l.Concept == concept.Name))
                    continue;

                var base_ = concept.Calculation == "Percent"
                    ? contract.Salary * concept.Value / 100m
                    : concept.Value;
                var amount = concept.Kind == "Ingreso" ? base_ : -base_;

                _db.PayrollLines.Add(new PayrollLine
                {
                    PayrollId = payroll.Id,
                    EmployeeId = contract.EmployeeId,
                    Concept = concept.Name,
                    Amount = Math.Round(amount, 2)
                });
            }
        }
        await _db.SaveChangesAsync(ct);
        return Ok(payroll);
    }

    /// <summary>Cierra la planilla y publica EmployeePayrollClosed → Contabilidad provisiona.</summary>
    [HttpPost("{id:guid}/close")]
    [RequirePermission("hr.payroll.close")]
    public async Task<IActionResult> Close(Guid id, CancellationToken ct)
    {
        var payroll = await _db.Payrolls.Include(p => p.Lines)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
        if (payroll is null) return NotFound();

        var result = payroll.Close();
        if (result.IsFailure)
            return BadRequest(new { error = result.Error.Message });

        await _db.SaveChangesAsync(ct);
        return Ok(payroll);
    }
}
