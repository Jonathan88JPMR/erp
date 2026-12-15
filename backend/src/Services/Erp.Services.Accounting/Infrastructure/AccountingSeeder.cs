using Erp.Services.Accounting.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Accounting.Infrastructure;

/// <summary>Datos iniciales de desarrollo: plan de cuentas demo (estilo PCGE peruano).</summary>
public static class AccountingSeeder
{
    public static readonly Guid DemoTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task SeedAsync(AccountingDbContext db)
    {
        if (await db.Accounts.AnyAsync())
            return;

        Account A(string code, string name, string type, bool postable = true)
            => new() { Code = code, Name = name, Type = type, IsPostable = postable, TenantId = DemoTenantId };

        var c10 = A("10", "Efectivo y equivalentes", "Activo", false);
        var c12 = A("12", "Cuentas por cobrar comerciales", "Activo", false);
        var c20 = A("20", "Mercaderías", "Activo", false);
        var c39 = A("39", "Depreciación acumulada", "Activo", false);
        var c40 = A("40", "Tributos por pagar", "Pasivo", false);
        var c41 = A("41", "Remuneraciones por pagar", "Pasivo", false);
        var c42 = A("42", "Cuentas por pagar comerciales", "Pasivo", false);
        var c60 = A("60", "Compras", "Gasto", false);
        var c62 = A("62", "Gastos de personal", "Gasto", false);
        var c68 = A("68", "Valuación y deterioro", "Gasto", false);
        var c69 = A("69", "Costo de ventas", "Gasto", false);
        var c70 = A("70", "Ventas", "Ingreso", false);

        db.Accounts.AddRange(
            c10, A("101", "Caja", "Activo"),
            c12, A("121", "Facturas por cobrar", "Activo"),
            c20, A("201", "Mercaderías almacén", "Activo"),
            c39, A("391", "Depreciación acumulada", "Activo"),
            c40, A("4011", "IGV por pagar", "Pasivo"),
            c41, A("411", "Remuneraciones por pagar", "Pasivo"),
            c42, A("421", "Facturas por pagar", "Pasivo"),
            c60, A("601", "Compra de mercaderías", "Gasto"),
            c62, A("621", "Sueldos y salarios", "Gasto"),
            c68, A("681", "Depreciación del período", "Gasto"),
            c69, A("691", "Costo de mercaderías vendidas", "Gasto"),
            c70, A("701", "Venta de mercaderías", "Ingreso"));

        await db.SaveChangesAsync();
    }
}
