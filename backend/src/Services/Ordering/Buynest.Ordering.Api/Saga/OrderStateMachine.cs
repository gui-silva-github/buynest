using Buynest.Contracts;
using MassTransit;

namespace Buynest.Ordering.Api.Saga
{
    /// <summary>Estado persistido da saga (uma linha por pedido).</summary>
    public sealed class OrderState : SagaStateMachineInstance
    {
        public Guid CorrelationId { get; set; } // = OrderId
        public string CurrentState { get; set; } = null!;
        public Guid TenantId { get; set; }
        public decimal Total { get; set; }
        public string PaymentMethod { get; set; } = null!;
        public string? PaymentToken { get; set; }
        public string? FailureReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>
    /// SAGA ORQUESTRADA (padrão State + Mediator): coordena serviços com CONSISTÊNCIA EVENTUAL.
    /// 
    /// OrderSubmitted -> ReserveStock -> StockReserved -> RequestPayment -> PaymentApproved -> ConfirmStock + OrderConfirmed
    ///                                -> StockReservationFailed -> OrderCancelled
    ///                                                                    -> PaymentRejected
    /// </summary>
    public sealed class OrderStateMachine : MassTransitStateMachine<OrderState>
    {
        public State ReservingStock { get; private set; } = null!;
        public State AwaitingPayment { get; private set; } = null!;
        public State Completed { get; private set; } = null!;
        public State Cancelled { get; private set; } = null!;

        public Event<OrderSubmitted> OrderSubmitted { get; private set; } = null!;
        public Event<StockReserved> StockReserved { get; private set; } = null!;
        public Event<StockReservationFailed> StockReservationFailed { get; private set; } = null!;
        public Event<PaymentApproved> PaymentApproved { get; private set; } = null!;
        public Event<PaymentRejected> PaymentRejected { get; private set; } = null!;

        public OrderStateMachine()
        {
            InstanceState(x => x.CurrentState);

            Event(() => OrderSubmitted, e => e.CorrelateById(ctx => ctx.Message.OrderId));
            Event(() => StockReserved, e => e.CorrelateById(ctx => ctx.Message.OrderId));
            Event(() => StockReservationFailed, e => e.CorrelateById(ctx => ctx.Message.OrderId));
            Event(() => PaymentApproved, e => e.CorrelateById(ctx => ctx.Message.OrderId));
            Event(() => PaymentRejected, e => e.CorrelateById(ctx => ctx.Message.OrderId));

            Initially(
                When(OrderSubmitted)
                    .Then(ctx =>
                    {
                        ctx.Saga.TenantId = ctx.Message.TenantId;
                        ctx.Saga.Total = ctx.Message.Total;
                        ctx.Saga.PaymentMethod = ctx.Message.PaymentMethod;
                        ctx.Saga.PaymentToken = ctx.Message.PaymentToken;
                        ctx.Saga.CreatedAt = DateTime.UtcNow;
                    })
                    .Publish(ctx => new ReserveStock(ctx.Message.OrderId, ctx.Message.TenantId, ctx.Message.Lines))
                    .TransitionTo(ReservingStock)
            );

            During(ReservingStock,
                When(StockReserved)
                    .Then(ctx => ctx.Saga.UpdatedAt = DateTime.UtcNow)
                    .Publish(ctx => new RequestPayment(
                        ctx.Saga.CorrelationId, ctx.Saga.TenantId, ctx.Saga.Total, ctx.Saga.PaymentMethod, ctx.Saga.PaymentToken
                    ))
                    .TransitionTo(AwaitingPayment),
                When(StockReservationFailed)
                    .Then(ctx => { ctx.Saga.FailureReason = ctx.Message.Reason; ctx.Saga.UpdatedAt = DateTime.UtcNow; })
                    .Publish(ctx => new OrderCancelled(ctx.Saga.CorrelationId, ctx.Message.Reason))
                    .TransitionTo(Cancelled)
            );

            During(AwaitingPayment,
                When(PaymentApproved)
                    .Then(ctx => ctx.Saga.UpdatedAt = DateTime.UtcNow)
                    .Publish(ctx => new ConfirmStock(ctx.Saga.CorrelationId))
                    .Publish(ctx => new OrderConfirmed(ctx.Saga.CorrelationId))
                    .TransitionTo(Completed),
                When(PaymentRejected)
                    .Then(ctx => { ctx.Saga.FailureReason = ctx.Message.Reason; ctx.Saga.UpdatedAt = DateTime.UtcNow; })
                    .Publish(ctx => new ReleaseStock(ctx.Saga.CorrelationId))
                    .Publish(ctx => new OrderCancelled(ctx.Saga.CorrelationId, ctx.Message.Reason))
                    .TransitionTo(Cancelled)
            );

            // mensagens duplicadas/atrasadas em estados finais são ignoradas
            During(Completed, Cancelled,
                Ignore(StockReserved), Ignore(StockReservationFailed),
                Ignore(PaymentApproved), Ignore(PaymentRejected), Ignore(OrderSubmitted));
        }
    }
}