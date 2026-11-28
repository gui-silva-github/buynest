using Buynest.Contracts;
using Buynest.Inventory.Api.Domain;

namespace Buynest.Inventory.Api.Application.Ports.In
{
    // PORTAS DE ENTRADA: o que o núcleo oferece. HTTP e RabbitMQ chamam estas interfaces.
    public record RegisterMovementInput(Guid ProductId, MovementType Type, int Quantity, string? Reason);

    public interface IStockManagementUseCase
    {
        Task RegisterProductAsync(Guid tenantId, Guid productId, string sku, string name, CancellationToken ct = default);
        Task RemoveProductAsync(Guid productId, CancellationToken ct = default);
        Task RegisterMovementAsync(RegisterMovementInput input, string? user, CancellationToken ct = default);
        Task SetMinimumAsync(Guid productId, int minimumQuantity, CancellationToken ct = default);
    }

    public record ReservationResult(bool Success, string? Reason = null)
    {
        public static ReservationResult Ok() => new(true);
        public static ReservationResult Fail(string reason) => new(false, reason);
    }

    public interface IStockReservationUseCase
    {
        Task<ReservationResult> ReserveAsync(Guid orderId, IReadOnlyList<OrderLine> lines, CancellationToken ct = default);
        Task ReleaseAsync(Guid orderId, CancellationToken ct = default);
        Task ConfirmAsync(Guid orderId, CancellationToken ct = default);
    }
}
