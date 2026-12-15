using Erp.Infrastructure.Security;
using Erp.Services.Accounting.Domain;
using Erp.Services.Accounting.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Accounting.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CostCentersController(AccountingDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await db.CostCenters.Where(c => c.IsActive).OrderBy(c => c.Code).ToListAsync(ct));

    [HttpPost]
    [RequirePermission("accounting.costcenters.create")]
    public async Task<IActionResult> Create([FromBody] CostCenter entity, CancellationToken ct)
    {
        db.CostCenters.Add(entity);
        await db.SaveChangesAsync(ct);
        return Ok(entity);
    }
}
