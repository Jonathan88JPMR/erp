using System.Text;
using Erp.Infrastructure.Security;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Sales.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Sales.Controllers;

/// <summary>Exportación de libros electrónicos PLE (SUNAT) — formato TXT pipe-separated.</summary>
[ApiController]
[Route("api/reports")]
public class PleReportsController : ControllerBase
{
    private readonly SalesDbContext _db;
    private readonly ITenantContext _tenant;

    public PleReportsController(SalesDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    /// <summary>PLE 140100 Registro de Ventas e Ingresos para el período YYYY-MM.</summary>
    [HttpGet("ple/sales")]
    public async Task<IActionResult> SalesBook([FromQuery] string period, CancellationToken ct)
    {
        if (!DateTime.TryParse($"{period}-01", out var first))
            return BadRequest(new { error = "period debe ser YYYY-MM" });
        var last = first.AddMonths(1);

        var invoices = await _db.Invoices
            .Where(i => i.IssuedAtUtc >= first && i.IssuedAtUtc < last)
            .OrderBy(i => i.IssuedAtUtc).ToListAsync(ct);

        var sb = new StringBuilder();
        var seq = 0;
        foreach (var i in invoices)
        {
            seq++;
            var voided = i.Status == "Void";
            var base_ = voided ? 0 : i.Subtotal;
            var igv = voided ? 0 : i.TaxAmount;
            var tot = voided ? 0 : i.Total;
            var tipoComp = i.DocumentType switch
            {
                "Boleta" => "03",
                "NotaCredito" => "07",
                "NotaDebito" => "08",
                _ => "01"
            };
            var tipoDoc = i.CustomerTaxId?.Length == 11 ? "6" : "1";
            var parts = i.Number.Split('-', 2);
            var serie = parts[0];
            var numero = parts.Length > 1 ? parts[1] : i.Number;
            var f = (i.IssuedAtUtc ?? i.CreatedAtUtc).ToString("dd/MM/yyyy");

            // Estructura PLE 140100 simplificada
            sb.AppendLine(string.Join('|',
                $"{first:yyyyMM}00", $"M{seq}", $"{seq:D8}",
                f, f, tipoComp, serie, numero, string.Empty,
                tipoDoc, i.CustomerTaxId ?? string.Empty, i.CustomerName,
                "0.00", "0.00", "0.00",
                base_.ToString("0.00"), "0.00",
                igv.ToString("0.00"), "0.00",
                "0.00", "0.00", "0.00", "0.00", "0.00", "0.00",
                tot.ToString("0.00"), i.Currency, "1.000",
                string.Empty, string.Empty,
                i.DocumentType == "NotaCredito" || i.DocumentType == "NotaDebito" ? "01" : string.Empty,
                i.ReferenceNumber ?? string.Empty, string.Empty,
                "1", voided ? "2" : "1", string.Empty));
        }
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/plain",
            $"LE{_tenant.TenantId:N}{first:yyyyMM}0014010000111_1.txt");
    }
}
