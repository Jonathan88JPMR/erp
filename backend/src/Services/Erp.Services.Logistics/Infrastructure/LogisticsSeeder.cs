using Erp.Services.Logistics.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Infrastructure;

/// <summary>Datos iniciales de desarrollo: almacén, productos y stock con capa de costo.</summary>
public static class LogisticsSeeder
{
    public static readonly Guid DemoTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task SeedAsync(LogisticsDbContext db)
    {
        if (!await db.Locations.AnyAsync())
        {
            var almacen = await db.Warehouses.FirstOrDefaultAsync();
            if (almacen is not null)
            {
                db.Locations.AddRange(
                    new Location { WarehouseId = almacen.Id, Code = "A-01-01", Description = "Pasillo A, estante 1, nivel 1", TenantId = DemoTenantId },
                    new Location { WarehouseId = almacen.Id, Code = "A-01-02", Description = "Pasillo A, estante 1, nivel 2", TenantId = DemoTenantId },
                    new Location { WarehouseId = almacen.Id, Code = "B-02-01", Description = "Pasillo B, estante 2, nivel 1", TenantId = DemoTenantId });
                db.Assets.AddRange(
                    new Asset { Code = "ACT-001", Name = "Montacargas Toyota 2T", SerialNo = "8FBK25-12345", WarehouseId = almacen.Id, TenantId = DemoTenantId },
                    new Asset { Code = "ACT-002", Name = "Empacadora industrial", WarehouseId = almacen.Id, TenantId = DemoTenantId });
                await db.SaveChangesAsync();

                var asset = await db.Assets.FirstOrDefaultAsync();
                db.MaintenanceOrders.Add(new MaintenanceOrder
                {
                    Number = "OM-000001", AssetId = asset!.Id, Type = "Preventivo",
                    Description = "Mantenimiento preventivo trimestral: cambio de aceite y revisión de cadena",
                    ScheduledAtUtc = DateTime.UtcNow.AddDays(10), Technician = "Taller externo SAC",
                    TenantId = DemoTenantId
                });
                await db.SaveChangesAsync();
            }
        }

        if (!await db.QualityChecks.AnyAsync())
        {
            var prod = await db.Products.FirstOrDefaultAsync();
            if (prod is not null)
            {
                var qc1 = new QualityCheck
                {
                    Number = "QC-000001", ProductId = prod.Id, Type = "Recepcion",
                    Reference = "OC-000001", Quantity = 20, Inspector = "Calidad",
                    TenantId = DemoTenantId
                };
                qc1.SetResult("Passed", "Muestra aprobada sin observaciones");
                db.QualityChecks.AddRange(qc1,
                    new QualityCheck
                    {
                        Number = "QC-000002", ProductId = prod.Id, Type = "Produccion",
                        Reference = "OP-000001", Quantity = 50, Inspector = "Calidad",
                        TenantId = DemoTenantId
                    });
                await db.SaveChangesAsync();
            }
        }

        if (!await db.Suppliers.AnyAsync())
        {
            db.Suppliers.AddRange(
                new Supplier
                {
                    Name = "Distribuidora Andina S.A.C.", TaxId = "20511223344",
                    ContactName = "María Vega", Phone = "+51 987 654 321",
                    Email = "ventas@andina.example", Address = "Av. Industrial 456, Lima",
                    Currency = "PEN", TenantId = DemoTenantId
                },
                new Supplier
                {
                    Name = "TechParts Import S.A.", TaxId = "20598765432",
                    ContactName = "Carlos Ramos", Phone = "+51 912 345 678",
                    Email = "ventas@techparts.example", Address = "Jr. Comercio 789, Callao",
                    Currency = "USD", TenantId = DemoTenantId
                });
            await db.SaveChangesAsync();
        }

        if (await db.Warehouses.AnyAsync() || await db.Products.AnyAsync())
            return;

        var warehouse = new Warehouse
        {
            Name = "Almacén Central",
            Address = "Av. Demo 123, Lima",
            TenantId = DemoTenantId
        };
        db.Warehouses.Add(warehouse);

        (string sku, string name, decimal price, decimal cost, decimal qty)[] items =
        [
            ("SKU-001", "Laptop empresarial 14\"", 3200m, 2400m, 15m),
            ("SKU-002", "Monitor 27\" Full HD", 750m, 520m, 30m),
            ("SKU-003", "Mouse inalámbrico", 65m, 32m, 120m),
            ("SKU-004", "Teclado mecánico", 180m, 95m, 60m),
            ("SKU-005", "Impresora láser multifuncional", 1450m, 980m, 12m),
            ("SKU-006", "Licencia software ERP (anual)", 500m, 0m, 0m),
        ];

        foreach (var (sku, name, price, cost, qty) in items)
        {
            var product = new Product
            {
                Sku = sku, Name = name, UnitPrice = price,
                IsStockable = qty > 0 || cost > 0,
                TenantId = DemoTenantId
            };
            db.Products.Add(product);

            if (qty <= 0) continue;

            db.StockItems.Add(new StockItem
            {
                ProductId = product.Id, WarehouseId = warehouse.Id,
                Quantity = qty, UnitCost = cost,
                TenantId = DemoTenantId
            });
            db.InventoryLayers.Add(new InventoryLayer
            {
                ProductId = product.Id, WarehouseId = warehouse.Id,
                InitialQuantity = qty, RemainingQuantity = qty, UnitCost = cost,
                TenantId = DemoTenantId
            });
        }

        await db.SaveChangesAsync();
    }
}
