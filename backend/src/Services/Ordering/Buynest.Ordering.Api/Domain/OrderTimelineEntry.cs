using Buynest.SharedKernel.Domain;

namespace Buynest.Ordering.Api.Domain
{
    /// <summary>Passos da saga que aparecem na linha do tempo do pedido.</summary>
    public enum OrderTimelineStep
    {
        OrderPlaced = 1,
        StockReserved = 2,
        StockReservationFailed = 3,
        PaymentRequested = 4,
        PaymentApproved = 5,
        PaymentRejected = 6,
        StockConfirmed = 7,
        StockReleased = 8,
        OrderConfirmed = 9,
        OrderCancelled = 10
    }

    /// <summary>
    /// "Read model" da linha do tempo: um registro por passo da saga, para a tela mostrar o andamento do pedido.
    /// Não participa das decisões: quem decide é a saga (OrderStateMachine).
    /// </summary>
    public sealed class OrderTimelineEntry : Entity, ITenantEntity
    {
        private OrderTimelineEntry() { }

        public Guid TenantId { get; private set; }
        public Guid OrderId { get; private set; }
        public OrderTimelineStep Step { get; private set; }
        public string? Detail { get; private set; }
        public DateTime OccurredAt { get; private set; }

        public static OrderTimelineEntry Create(Guid tenantId, Guid orderId, OrderTimelineStep step, string? detail, DateTime occurredAt) => new()
        {
            TenantId = tenantId,
            OrderId = orderId,
            Step = step,
            Detail = detail,
            OccurredAt = occurredAt
        };
    }
}