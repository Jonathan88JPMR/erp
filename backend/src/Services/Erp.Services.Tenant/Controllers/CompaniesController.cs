using Erp.Services.Tenant.Domain;
using Erp.Services.Tenant.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Tenant.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CompaniesController : ControllerBase
{
    private readonly TenantDbContext _db;

    public CompaniesController(TenantDbContext db) => _db = db;

    /// <summary>Empresas accesibles para el selector (ignora el filtro de tenant).</summary>
    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken ct)
        => Ok(await _db.Companies.IgnoreQueryFilters()
            .Where(c => c.IsActive)
            .Select(c => new { c.Id, c.Name, c.Sector, c.Currency,
                c.DisplayName, c.LogoData, c.PrimaryColor, c.SecondaryColor, c.FeatureFlags })
            .ToListAsync(ct));

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.Companies.Take(100).ToListAsync(ct));

    /// <summary>Todas las empresas (administración multiempresa; ignora el filtro de tenant).</summary>
    [HttpGet("all")]
    public async Task<IActionResult> GetAllTenants(CancellationToken ct)
        => Ok(await _db.Companies.IgnoreQueryFilters()
            .Select(c => new { c.Id, c.Name, c.TaxId, c.Sector, c.Currency, c.IsActive,
                c.DisplayName, c.LogoData, c.PrimaryColor, c.SecondaryColor })
            .ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.Companies.FindAsync([id], ct) is { } e ? Ok(e) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Company entity, CancellationToken ct)
    {
        // Una empresa nueva es su propio tenant (TenantId = su Id).
        entity.TenantId = entity.Id;
        _db.Companies.Add(entity);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }

    /// <summary>Parámetros operativos de la empresa (moneda, impuestos, series, costeo).</summary>
    [HttpGet("{id:guid}/parameters")]
    public async Task<IActionResult> GetParameters(Guid id, CancellationToken ct)
    {
        var company = await _db.Companies.IgnoreQueryFilters()
            .Where(c => c.Id == id)
            .Select(c => new { c.Id, c.Name, c.Currency, c.Parameters })
            .FirstOrDefaultAsync(ct);
        return company is null ? NotFound() : Ok(company);
    }

    [HttpPut("{id:guid}/parameters")]
    public async Task<IActionResult> UpdateParameters(Guid id, [FromBody] string parametersJson, CancellationToken ct)
    {
        var company = await _db.Companies.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (company is null) return NotFound();
        company.Parameters = parametersJson;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    public record BrandingRequest(string? DisplayName, string? LogoData,
        string? PrimaryColor, string? SecondaryColor);

    /// <summary>Branding white-label: logo (data URL), colores y nombre visible.</summary>
    [HttpPut("{id:guid}/branding")]
    public async Task<IActionResult> UpdateBranding(Guid id, [FromBody] BrandingRequest request, CancellationToken ct)
    {
        var company = await _db.Companies.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (company is null) return NotFound();
        company.DisplayName = request.DisplayName;
        company.LogoData = request.LogoData;
        if (!string.IsNullOrWhiteSpace(request.PrimaryColor)) company.PrimaryColor = request.PrimaryColor;
        if (!string.IsNullOrWhiteSpace(request.SecondaryColor)) company.SecondaryColor = request.SecondaryColor;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPut("{id:guid}/feature-flags")]
    public async Task<IActionResult> UpdateFeatureFlags(Guid id, [FromBody] string flagsJson, CancellationToken ct)
    {
        var company = await _db.Companies.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (company is null) return NotFound();
        company.FeatureFlags = flagsJson;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
