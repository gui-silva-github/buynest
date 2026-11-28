using Buynest.Identity.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Buynest.Identity.Api.Persistence
{
    public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
    {
        public DbSet<Tenant> Tenants => Set<Tenant>();
        public DbSet<User> Users => Set<User>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Tenant>(e =>
            {
                e.ToTable("tenants");
                e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            });

            modelBuilder.Entity<User>(e =>
            {
                e.ToTable("users");
                e.Property(x => x.Name).HasMaxLength(150).IsRequired();
                e.Property(x => x.Email).HasMaxLength(200).IsRequired();
                e.Property(x => x.Role).HasMaxLength(30).IsRequired();
                e.HasIndex(x => x.Email).IsUnique();
                e.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId);
            });
        }
    }
}
