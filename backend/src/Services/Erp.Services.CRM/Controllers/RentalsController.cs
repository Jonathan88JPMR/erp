using Erp.Infrastructure.Security;
using Erp.Services.CRM.Domain;
using Erp.Services.CRM.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.CRM.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RentalsController(CRMDbContext db, IPublishEndpoint bus) : ControllerBase
{
    public record CreateRentalRequest(Guid PropertyId, Guid CustomerId, DateOnly StartDate,
        DateOnly EndDate, decimal MonthlyRent, decimal Deposit, string? Currency);

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await db.RentalContracts
            .Include(r => r.Property)
            .Include(r => r.Customer)
            .Include(r => r.Installments.OrderBy(i => i.Number))
            .OrderByDescending(r => r.CreatedAtUtc).Take(100).ToListAsync(ct));

    /// <summary>Contrato + cronograma de cuotas mensuales automático + propiedad → Rented.</summary>
    [HttpPost]
    [RequirePermission("crm.rentals.create")]
    public async Task<IActionResult> Create([FromBody] CreateRentalRequest request, CancellationToken ct)
    {
        var property = await db.Properties.FirstOrDefaultAsync(p => p.Id == request.PropertyId, ct);
        if (property is null) return NotFound(new { error = "Propiedad no encontrada." });
        if (property.Status is not ("Available" or "Reserved"))
            return BadRequest(new { error = $"La propiedad no está disponible ({property.Status})." });
        if (request.EndDate <= request.StartDate)
            return BadRequest(new { error = "La fecha fin debe ser posterior al inicio." });
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId, ct);
        if (customer is null) return NotFound(new { error = "Cliente no encontrado." });

        var count = await db.RentalContracts.IgnoreQueryFilters().CountAsync(ct);
        var contract = new RentalContract
        {
            Number = $"ALQ-{(count + 1):D5}",
            PropertyId = property.Id,
            CustomerId = customer.Id,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            MonthlyRent = request.MonthlyRent,
            Deposit = request.Deposit,
            Currency = request.Currency ?? property.Currency
        };
        contract.GenerateSchedule();

        property.Status = "Rented";
        db.RentalContracts.Add(contract);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = contract.Id }, contract);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await db.RentalContracts.Include(r => r.Installments)
            .FirstOrDefaultAsync(r => r.Id == id, ct) is { } e ? Ok(e) : NotFound();

    /// <summary>
    /// Registra el pago de una cuota: la marca pagada y publica PaymentReceived,
    /// que Tesorería/Finanzas/Contabilidad procesan como cualquier cobro.
    /// </summary>
    [HttpPost("installments/{id:guid}/pay")]
    [RequirePermission("crm.rentals.pay")]
    public async Task<IActionResult> PayInstallment(Guid id, CancellationToken ct)
    {
        var installment = await db.RentInstallments
            .Include(i => i.RentalContract!).ThenInclude(r => r.Customer)
            .FirstOrDefaultAsync(i => i.Id == id, ct);
        if (installment is null) return NotFound();

        var result = installment.MarkPaid();
        if (result.IsFailure) return BadRequest(new { error = result.Error!.Message });
        await db.SaveChangesAsync(ct);

        var contract = installment.RentalContract!;
        await bus.Publish(new PaymentReceived
        {
            TenantId = installment.TenantId,
            PaymentId = installment.Id,
            Reference = $"RENTA-{contract.Number}-C{installment.Number:D2}",
            Amount = installment.Amount,
            Currency = contract.Currency,
            Method = "Alquiler",
            CustomerName = contract.Customer?.Name
        }, ct);

        return Ok(installment);
    }

    /// <summary>Termina el contrato y libera la propiedad.</summary>
    [HttpPost("{id:guid}/terminate")]
    [RequirePermission("crm.rentals.terminate")]
    public async Task<IActionResult> Terminate(Guid id, CancellationToken ct)
    {
        var contract = await db.RentalContracts.Include(r => r.Property)
            .FirstOrDefaultAsync(r => r.Id == id, ct);
        if (contract is null) return NotFound();

        var result = contract.Terminate();
        if (result.IsFailure) return BadRequest(new { error = result.Error!.Message });
        if (contract.Property is not null)
            contract.Property.Status = "Available";

        await db.SaveChangesAsync(ct);
        return Ok(contract);
    }

    /// <summary>Cuotas vencidas de todos los contratos del tenant.</summary>
    [HttpGet("overdue")]
    public async Task<IActionResult> Overdue(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return Ok(await db.RentInstallments
            .Where(i => i.Status == "Pending" && i.DueDate < today)
            .Include(i => i.RentalContract)
            .OrderBy(i => i.DueDate)
            .Take(200).ToListAsync(ct));
    }
}
