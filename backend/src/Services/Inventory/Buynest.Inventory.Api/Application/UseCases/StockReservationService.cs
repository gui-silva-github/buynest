using Buynest.Contracts;
using Buynest.Inventory.Api.Application.Ports.In;
using Buynest.Inventory.Api.Application.Ports.Out;

namespace Buynest.Inventory.Api.Application.UseCases
{
    /// <summary>Reserva "tudo ou nada": se UM item não tiver saldo, nenhum é reservado.</summary>
    public sealed class StockReservationService(IStockRepository repository) : IStockReservationUseCase
    {
        public async Task<ReservationResult> ReserveAsync(Guid orderId, IReadOnlyList<OrderLine> lines, CancellationToken ct = default)
        {
            // idempotência: a mesma mensagem pode ser reentregue
            if (await repository.OrderHasReservationsAsync(orderId, ct))
                return ReservationResult.Ok();

            var quantities = lines
                .GroupBy(l => l.ProductId)
                .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

            var items = await repository.GetByProductIdsAsync(quantities.Keys, ct);

            var missing = quantities.Keys.Except(items.Select(i => i.ProductId)).ToList();
            if (missing.Count > 0)
                return ReservationResult.Fail("Produto sem cadastro de estoque.");

            var insufficient = items.Where(i => !i.CanReserve(quantities[i.ProductId])).ToList();
            if (insufficient.Count > 0)
                return ReservationResult.Fail("Estoque insuficiente: " + string.Join(", ",
                    insufficient.Select(i => $"{i.ProductName} (disp. {i.QuantityAvailable})")));

            foreach (var item in items)
                item.Reserve(orderId, quantities[item.ProductId]);

            await repository.SaveChangesAsync(ct); // DbUpdateConcurrencyException -> retry do MassTransit
            return ReservationResult.Ok();
        }

        public async Task ReleaseAsync(Guid orderId, CancellationToken ct = default)
        {
            foreach (var item in await repository.GetWithPendingReservationsAsync(orderId, ct))
                item.ReleaseReservation(orderId);
            await repository.SaveChangesAsync(ct);
        }

        public async Task ConfirmAsync(Guid orderId, CancellationToken ct = default)
        {
            foreach (var item in await repository.GetWithPendingReservationsAsync(orderId, ct))
                item.ConfirmReservation(orderId);
            await repository.SaveChangesAsync(ct);
        }
    }
}
