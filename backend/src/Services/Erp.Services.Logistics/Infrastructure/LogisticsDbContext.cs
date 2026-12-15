using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Logistics.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Infrastructure;

public class LogisticsDbContext : ErpDbContext
{
    public LogisticsDbContext(DbContextOptions<LogisticsDbContext> options, ITenantContext tenantContext, ICurrentUser currentUser)
        : base(options, tenantContext, currentUser) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<StockItem> StockItems => Set<StockItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<BillOfMaterial> BillOfMaterials => Set<BillOfMaterial>();
    public DbSet<BillOfMaterialLine> BillOfMaterialLines => Set<BillOfMaterialLine>();
    public DbSet<ProductionOrder> ProductionOrders => Set<ProductionOrder>();
    public DbSet<InventoryLayer> InventoryLayers => Set<InventoryLayer>();
    public DbSet<WarehouseTransfer> WarehouseTransfers => Set<WarehouseTransfer>();
    public DbSet<WarehouseTransferLine> WarehouseTransferLines => Set<WarehouseTransferLine>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<DispatchGuide> DispatchGuides => Set<DispatchGuide>();
    public DbSet<DispatchGuideLine> DispatchGuideLines => Set<DispatchGuideLine>();
    public DbSet<PhysicalCount> PhysicalCounts => Set<PhysicalCount>();
    public DbSet<PhysicalCountLine> PhysicalCountLines => Set<PhysicalCountLine>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<MaintenanceOrder> MaintenanceOrders => Set<MaintenanceOrder>();
    public DbSet<QualityCheck> QualityChecks => Set<QualityCheck>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<StockItem>(b =>
        {
            b.HasIndex(s => new { s.ProductId, s.WarehouseId }).IsUnique();
            b.HasOne(s => s.Product).WithMany().HasForeignKey(s => s.ProductId);
            b.HasOne(s => s.Warehouse).WithMany().HasForeignKey(s => s.WarehouseId);
        });

        modelBuilder.Entity<PurchaseOrder>(b =>
        {
            b.HasMany(p => p.Lines)
                .WithOne()
                .HasForeignKey(l => l.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Cascade);
            b.Ignore(p => p.TotalAmount);
        });

        modelBuilder.Entity<InventoryLayer>(b =>
        {
            b.HasIndex(l => new { l.ProductId, l.WarehouseId, l.RemainingQuantity });
        });

        modelBuilder.Entity<WarehouseTransfer>(b =>
        {
            b.HasIndex(t => t.Number);
            b.HasMany(t => t.Lines)
                .WithOne(l => l.Transfer)
                .HasForeignKey(l => l.TransferId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
