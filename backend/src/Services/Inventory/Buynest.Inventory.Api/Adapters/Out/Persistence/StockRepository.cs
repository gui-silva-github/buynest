using Buynest.Inventory.Api.Application.Ports.Out;
using Buynest.Inventory.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Buynest.Inventory.Api.Adapters.Out.Persistence
{
    public sealed class StockRepository(InventoryDbContext db) : IStockRepository
    {
        // carrega só as reservas PENDENTES (filtered include) -  o histórico de movimentos não é necessário para escrever
        private IQueryable<StockItem> WithPendingReservations() =>
            db.StockItems.Include(i => i.Reservations.Where(r => r.Status == ReservationStatus.Pending));

        public Task<StockItem?> GetByProductIdAsync(Guid productId, CancellationToken ct = default) =>
            WithPendingReservations().FirstOrDefaultAsync(i => i.ProductId == productId, ct);

        public Task<List<StockItem>> GetByProductIdsAsync(IReadOnlyCollection<Guid> productIds, CancellationToken ct = default) =>
            WithPendingReservations().Where(i => productIds.Contains(i.ProductId)).ToListAsync(ct);

        public Task<List<StockItem>> GetWithPendingReservationsAsync(Guid orderId, CancellationToken ct = default) =>
            WithPendingReservations()
                .Where(i => i.Reservations.Any(r => r.OrderId == orderId && r.Status == ReservationStatus.Pending))
                .ToListAsync(ct);

        public Task<bool> OrderHasReservationsAsync(Guid orderId, CancellationToken ct = default) =>
            db.StockReservations.AnyAsync(r => r.OrderId == orderId, ct);

        public void Add(StockItem item) => db.StockItems.Add(item);
        public void Remove(StockItem item) => db.StockItems.Remove(item);
        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    }
}
