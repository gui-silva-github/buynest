using Buynest.BuildingBlocks.Messaging;
using Buynest.BuildingBlocks.Persistence;
using Buynest.Ordering.Api.Domain;
using Buynest.Ordering.Api.Saga;
using Buynest.SharedKernel.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Buynest.Ordering.Api.Infrastructure
{
    public sealed class OrderingDbContext(DbContextOptions<OrderingDbContext> options, ITenantContext tenant) : DbContext(options)
    {
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderState> OrderSagas => Set<OrderState>();
        public DbSet<OrderTimelineEntry> OrderTimeline => Set<OrderTimelineEntry>();

        private Guid? CurrentTenantId => tenant.HasTenant ? tenant.TenantId : null;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Order>(e =>
            {
                e.ToTable("orders");
                e.Property(x => x.Number).HasMaxLength(30).IsRequired();
                e.Property(x => x.CustomerName).HasMaxLength(150).IsRequired();
                e.Property(x => x.PaymentMethod).HasMaxLength(30).IsRequired();
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                e.Property(x => x.Total).HasPrecision(18, 2);
                e.Property(x => x.CancelReason).HasMaxLength(500);
                e.HasIndex(x => new { x.TenantId, x.CreatedAt });
                e.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
                e.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
                e.HasQueryFilter(x => CurrentTenantId == null || x.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<OrderItem>(e =>
            {
                e.ToTable("order_items");
                e.Property(x => x.Sku).HasMaxLength(30);
                e.Property(x => x.ProductName).HasMaxLength(150);
                e.Property(x => x.UnitPrice).HasPrecision(18, 2);
                e.Ignore(x => x.Subtotal);
            });

            modelBuilder.Entity<OrderTimelineEntry>(e =>
            {
                e.ToTable("order_timeline");
                e.Property(x => x.Step).HasConversion<string>().HasMaxLength(30);
                e.Property(x => x.Detail).HasMaxLength(500);
                // um registro por passo: mensagem repetida não duplica a linha do tempo
                e.HasIndex(x => new { x.OrderId, x.Step }).IsUnique();
                e.HasQueryFilter(x => CurrentTenantId == null || x.TenantId == CurrentTenantId);
            });

            new OrderStateMap().Configure(modelBuilder); // tabela da saga no mesmo banco

            modelBuilder.AddMessagingTables();
            modelBuilder.UseClientGeneratedIds();
        }
    }
}