using Erp.Infrastructure.Security;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Accounting.Application;
using Erp.Services.Accounting.Domain;
using Erp.Services.Accounting.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Accounting.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FixedAssetsController(AccountingDbContext db, DepreciationService depreciation, ITenantContext tenant) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await db.FixedAssets.OrderBy(a => a.Code).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await db.FixedAssets.FindAsync([id], ct) is { } e ? Ok(e) : NotFound();

    [HttpPost]
    [RequirePermission("accounting.fixedassets.create")]
    public async Task<IActionResult> Create([FromBody] FixedAsset entity, CancellationToken ct)
    {
        db.FixedAssets.Add(entity);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }

    /// <summary>
    /// Corre la depreciación del período (formato yyyy-MM) para todos los activos:
    /// un asiento por activo (Debe gasto / Haber depreciación acumulada),
    /// idempotente por SourceEvent "Depreciation:{assetId}:{period}".
    /// </summary>
    [HttpPost("depreciate")]
    [RequirePermission("accounting.fixedassets.depreciate")]
    public async Task<IActionResult> Depreciate([FromQuery] string period, CancellationToken ct)
    {
        var generated = await depreciation.RunForTenantAsync(tenant.TenantId, period, ct);
        return Ok(new { period, assets = generated.Count, details = generated });
    }
}
