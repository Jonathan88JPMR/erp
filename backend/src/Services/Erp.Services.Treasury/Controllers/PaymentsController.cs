using Erp.Infrastructure.Security;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Treasury.Domain;
using Erp.Services.Treasury.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Treasury.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly TreasuryDbContext _db;
    private readonly ITenantContext _tenant;

    public PaymentsController(TreasuryDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public record CreatePaymentRequest(string Reference, decimal Amount, string Currency,
        string Method, string? CustomerName, Guid? CustomerId, Guid? ReceivableId);

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Payments.OrderByDescending(p => p.PaymentDate).Take(100).ToListAsync(ct));

    /// <summary>Registra un cobro. Publica PaymentReceived → Contabilidad asienta automáticamente.</summary>
    [HttpPost]
    [RequirePermission("treasury.payments.create")]
    public async Task<IActionResult> Create([FromBody] CreatePaymentRequest request, CancellationToken ct)
    {
        if (request.Amount <= 0)
            return BadRequest(new { error = "El monto debe ser mayor a cero." });

        var payment = Payment.Create(request.Reference, request.Amount,
            request.Currency ?? "PEN", request.Method, request.CustomerName, _tenant.TenantId,
            request.CustomerId, request.ReceivableId);

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetAll), new { id = payment.Id }, payment);
    }
}
