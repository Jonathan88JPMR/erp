using Erp.Infrastructure.Security;
using Erp.Services.CRM.Domain;
using Erp.Services.CRM.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.CRM.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReservationsController(CRMDbContext db) : ControllerBase
{
    public record CreateReservationRequest(Guid PropertyId, Guid CustomerId, int DaysValid = 3);

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await db.Reservations.Include(r => r.Property)
            .OrderByDescending(r => r.CreatedAtUtc).Take(100).ToListAsync(ct));

    /// <summary>Reserva una propiedad por N días; al vencer se libera automáticamente (release-expired).</summary>
    [HttpPost]
    [RequirePermission("crm.reservations.create")]
    public async Task<IActionResult> Create([FromBody] CreateReservationRequest request, CancellationToken ct)
    {
        var property = await db.Properties.FirstOrDefaultAsync(p => p.Id == request.PropertyId, ct);
        if (property is null) return NotFound(new { error = "Propiedad no encontrada." });
        if (property.Status != "Available")
            return Conflict(new { error = $"La propiedad no está disponible ({property.Status})." });
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId, ct);
        if (customer is null) return NotFound(new { error = "Cliente no encontrado." });

        var reservation = new Reservation
        {
            PropertyId = property.Id,
            CustomerId = customer.Id,
            CustomerName = customer.Name,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(request.DaysValid)
        };
        property.Status = "Reserved";

        db.Reservations.Add(reservation);
        await db.SaveChangesAsync(ct);
        return Ok(reservation);
    }

    [HttpPost("{id:guid}/cancel")]
    [RequirePermission("crm.reservations.cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var reservation = await db.Reservations.Include(r => r.Property)
            .FirstOrDefaultAsync(r => r.Id == id, ct);
        if (reservation is null) return NotFound();
        if (reservation.Status != "Active")
            return BadRequest(new { error = $"La reserva ya está {reservation.Status}." });

        reservation.Cancel();
        if (reservation.Property is not null)
            reservation.Property.Status = "Available";
        await db.SaveChangesAsync(ct);
        return Ok(reservation);
    }

    /// <summary>Marca vencidas las reservas activas pasadas de fecha y libera sus propiedades.</summary>
    [HttpPost("release-expired")]
    public async Task<IActionResult> ReleaseExpired(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var expired = await db.Reservations
            .Where(r => r.Status == "Active" && r.ExpiresAtUtc < now)
            .Include(r => r.Property)
            .ToListAsync(ct);

        foreach (var r in expired)
        {
            r.Expire();
            if (r.Property is not null)
                r.Property.Status = "Available";
        }
        await db.SaveChangesAsync(ct);
        return Ok(new { released = expired.Count });
    }
}
