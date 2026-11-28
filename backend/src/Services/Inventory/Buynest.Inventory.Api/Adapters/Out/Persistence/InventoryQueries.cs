using Buynest.BuildingBlocks.Persistence;
using Buynest.Inventory.Api.Application.Ports.Out;
using Buynest.Inventory.Api.Domain;
using Buynest.SharedKernel.Paging;
using Microsoft.EntityFrameworkCore;

namespace Buynest.Inventory.Api.Adapters.Out.Persistence
{
    public sealed class InventoryQueries(InventoryDbContext db) : IInventoryQueries
    {
        public Task<PagedResult<StockItemResponse>> ListAsync(PagedRequest page, bool? belowMinimum, CancellationToken ct = default)
        {
            var query = db.StockItems.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(page.Search))
            {
                var term = $"%{page.Search.Trim()}%";
                query = query.Where(i => EF.Functions.ILike(i.ProductName, term) || EF.Functions.ILike(i.Sku, term));
            }

            if (belowMinimum == true)
                query = query.Where(i => i.QuantityOnHand - i.QuantityReserved <= i.MinimumQuantity);

            return query
                .OrderBy(i => i.ProductName)
                .Select(i => new StockItemResponse(
                    i.Id, i.ProductId, i.Sku, i.ProductName, i.QuantityOnHand, i.QuantityReserved,
                    i.QuantityOnHand - i.QuantityReserved, i.MinimumQuantity,
                    i.QuantityOnHand - i.QuantityReserved <= i.MinimumQuantity, i.UpdatedAt
                ))
                .ToPagedResultAsync(page, ct);
        }

        public Task<StockItemResponse?> GetByProductIdAsync(Guid productId, CancellationToken ct = default) =>
            db.StockItems.AsNoTracking()
                .Where(i => i.ProductId == productId)
                .Select(i => new StockItemResponse(
                    i.Id, i.ProductId, i.Sku, i.ProductName, i.QuantityOnHand, i.QuantityReserved,
                    i.QuantityOnHand - i.QuantityReserved, i.MinimumQuantity,
                    i.QuantityOnHand - i.QuantityReserved <= i.MinimumQuantity, i.UpdatedAt
                ))
                .FirstOrDefaultAsync(ct);
        
        public async Task<PagedResult<StockMovementResponse>> ListMovementsAsync(Guid productId, PagedRequest page, CancellationToken ct = default)
        {
            var itemId = await db.StockItems.Where(i => i.ProductId == productId).Select(i => (Guid?)i.Id).FirstOrDefaultAsync(ct);
            if (itemId is null)
                return new PagedResult<StockMovementResponse>([], page.SafePageIndex, page.SafePageSize, 0);

            return await db.StockMovements.AsNoTracking()
                .Where(m => m.StockItemId == itemId)
                .OrderByDescending(m => m.CreatedAt)
                .Select(m => new StockMovementResponse(m.Id, m.Type, m.QuantityDelta, m.BalanceAfter, m.Reason, m.CreatedBy, m.OrderId, m.CreatedAt))
                .ToPagedResultAsync(page, ct);
        }
    }
}
