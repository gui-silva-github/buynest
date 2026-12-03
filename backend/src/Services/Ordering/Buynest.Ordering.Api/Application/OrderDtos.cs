using Buynest.Ordering.Api.Domain;

namespace Buynest.Ordering.Api.Application
{
    public record PlaceOrderItem(Guid ProductId, int Quantity);
    /// <param name="PaymentToken">Cartão: PaymentMethod do Stripe ("pm_...") criado no navegador pelo Stripe Elements.</param>
    public record PlaceOrderRequest(string PaymentMethod, IReadOnlyList<PlaceOrderItem> Items, string? PaymentToken = null);

    public record OrderListItem(
        Guid Id, string Number, string CustomerName, OrderStatus Status,
        string PaymentMethod, decimal Total, int ItemsCount, DateTime CreatedAt
    );

    public record OrderItemResponse(Guid ProductId, string Sku, string ProductName, decimal UnitPrice, int Quantity, decimal Subtotal);

    public record OrderTimelineEntryResponse(OrderTimelineStep Step, string? Detail, DateTime OccurredAt);

    public record OrderResponse(
        Guid Id, string Number, Guid CustomerId, string CustomerName, OrderStatus Status,
        string PaymentMethod, decimal Total, string? CancelReason, DateTime CreatedAt, DateTime? UpdatedAt,
        IReadOnlyList<OrderItemResponse> Items, IReadOnlyList<OrderTimelineEntryResponse> Timeline
    );
}
