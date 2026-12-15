using System.Text;
using Erp.Infrastructure.Security;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Controllers;

/// <summary>Exportación PLE 080100 Registro de Compras (SUNAT).</summary>
[ApiController]
[Route("api/reports")]
public class PleReportsController : ControllerBase
{
    private readonly LogisticsDbContext _db;
    private readonly ITenantContext _tenant;

    public PleReportsController(LogisticsDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    [HttpGet("ple/purchases")]
    public async Task<IActionResult> PurchasesBook([FromQuery] string period, CancellationToken ct)
    {
        if (!DateTime.TryParse($"{period}-01", out var first))
            return BadRequest(new { error = "period debe ser YYYY-MM" });
        var last = first.AddMonths(1);

        var orders = await _db.PurchaseOrders
            .Include(o => o.Supplier)
            .Where(o => o.Status == "Received" && o.OrderDate >= first && o.OrderDate < last)
            .OrderBy(o => o.OrderDate).ToListAsync(ct);

        var sb = new StringBuilder();
        var seq = 0;
        foreach (var o in orders)
        {
            seq++;
            var total = o.TotalAmount;
            var base_ = Math.Round(total / 1.18m, 2);
            var igv = total - base_;
            var taxId = o.Supplier?.TaxId ?? string.Empty;
            var parts = o.Number.Split('-', 2);
            var f = o.OrderDate.ToString("dd/MM/yyyy");

            // Estructura PLE 080100 simplificada
            sb.AppendLine(string.Join('|',
                $"{first:yyyyMM}00", $"M{seq}", $"{seq:D8}",
                f, f, "01", parts[0], parts.Length > 1 ? parts[1] : o.Number, string.Empty,
                taxId.Length == 11 ? "6" : "1", taxId, o.SupplierName,
                base_.ToString("0.00"), igv.ToString("0.00"),
                "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00",
                "0.00", "0.00", "0.00",
                total.ToString("0.00"), o.Currency, "1.000",
                string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
                "0.00", string.Empty, string.Empty,
                "1", string.Empty, string.Empty, string.Empty, "1"));
        }
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/plain",
            $"LE{_tenant.TenantId:N}{first:yyyyMM}0008010000111_1.txt");
    }
}
