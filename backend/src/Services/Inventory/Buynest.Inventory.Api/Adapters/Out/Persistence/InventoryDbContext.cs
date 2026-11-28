using Buynest.BuildingBlocks.Messaging;
using Buynest.BuildingBlocks.Persistence;
using Buynest.Inventory.Api.Domain;
using Buynest.SharedKernel.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Buynest.Inventory.Api.Adapters.Out.Persistence
{
    public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options, ITenantContext tenant) : DbContext(options)
    {
        public DbSet<StockItem> StockItems => Set<StockItem>();
        public DbSet<StockMovement> StockMovements => Set<StockMovement>();
        public DbSet<StockReservation> StockReservations => Set<StockReservation>();

        private Guid? CurrentTenantId => tenant.HasTenant ? tenant.TenantId : null;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<StockItem>(e =>
            {
                e.ToTable("stock_items");
                e.HasKey(x => x.Id);
                e.Property(x => x.Sku).HasMaxLength(30).IsRequired();
                e.Property(x => x.ProductName).HasMaxLength(150).IsRequired();
                e.Property(x => x.Version).IsRowVersion(); // Npgsql: uint + IsRowVersion = coluna de sistema xmin
                e.HasIndex(x => x.ProductId).IsUnique();
                e.HasIndex(x => x.TenantId);
                e.Ignore(x => x.QuantityAvailable);
                e.Ignore(x => x.IsBelowMinimum);

                e.HasMany(x => x.Movements).WithOne().HasForeignKey(m => m.StockItemId).OnDelete(DeleteBehavior.Cascade);
                e.HasMany(x => x.Reservations).WithOne().HasForeignKey(r => r.StockItemId).OnDelete(DeleteBehavior.Cascade);
                e.Navigation(x => x.Movements).UsePropertyAccessMode(PropertyAccessMode.Field);
                e.Navigation(x => x.Reservations).UsePropertyAccessMode(PropertyAccessMode.Field);

                e.HasQueryFilter(x => CurrentTenantId == null || x.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<StockMovement>(e =>
            {
                e.ToTable("stock_movements");
                e.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
                e.Property(x => x.Reason).HasMaxLength(300);
                e.Property(x => x.CreatedBy).HasMaxLength(150);
                e.HasIndex(x => new { x.StockItemId, x.CreatedAt });
            });

            modelBuilder.Entity<StockReservation>(e =>
            {
                e.ToTable("stock_reservations");
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                e.HasIndex(x => x.OrderId);
            });

            modelBuilder.AddMessagingTables();
            modelBuilder.UseClientGeneratedIds();
        }
    }
}
