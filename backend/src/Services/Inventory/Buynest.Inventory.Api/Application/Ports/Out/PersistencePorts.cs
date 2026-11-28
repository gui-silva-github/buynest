using Buynest.Inventory.Api.Domain;
using Buynest.SharedKernel.Paging;

namespace Buynest.Inventory.Api.Application.Ports.Out
{
    // PORTAS DE SAÍDA: o que o núcleo precisa do "mundo de fora" (persistência).
    public interface IStockRepository
    {
        Task<StockItem?> GetByProductIdAsync(Guid productId, CancellationToken ct = default);
        Task<List<StockItem>> GetByProductIdsAsync(IReadOnlyCollection<Guid> productIds, CancellationToken ct = default);
        Task<List<StockItem>> GetWithPendingReservationsAsync(Guid orderId, CancellationToken ct = default);
        Task<bool> OrderHasReservationsAsync(Guid orderId, CancellationToken ct = default);
        void Add(StockItem item);
        void Remove(StockItem item);
        Task SaveChangesAsync(CancellationToken ct = default); 
    }

    public record StockItemResponse(
        Guid Id, Guid ProductId, string Sku, string ProductName,
        int QuantityOnHand, int QuantityReserved, int QuantityAvailable,
        int MinimumQuantity, bool IsBelowMinimum, DateTime UpdatedAt
    );

    public record StockMovementResponse(
        Guid Id, MovementType Type, int QuantityDelta, int BalanceAfter,
        string? Reason, string? CreatedBy, Guid? OrderId, DateTime CreatedAt
    );

    public interface IInventoryQueries
    {
        Task<PagedResult<StockItemResponse>> ListAsync(PagedRequest page, bool? belowMinimum, CancellationToken ct = default);
        Task<StockItemResponse?> GetByProductIdAsync(Guid productId, CancellationToken ct = default);
        Task<PagedResult<StockMovementResponse>> ListMovementsAsync(Guid productId, PagedRequest page, CancellationToken ct = default);
    }
}
