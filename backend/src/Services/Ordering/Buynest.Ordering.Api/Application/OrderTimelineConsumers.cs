using Buynest.Contracts;
using Buynest.Ordering.Api.Domain;
using Buynest.Ordering.Api.Infrastructure;
using Buynest.Ordering.Api.Realtime;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Buynest.Ordering.Api.Application
{
    /// <summary>
    /// Grava um passo da saga na linha do tempo do pedido e avisa o front via SignalR.
    /// Os consumers abaixo apenas OBSERVAM as mensagens que a saga e os outros serviços já trocam:
    /// cada um tem a sua própria fila, então a saga continua recebendo tudo normalmente.
    /// </summary>
    public sealed class OrderTimelineRecorder(OrderingDbContext db, IOrderNotifier notifier)
    {
        /// <summary>Adiciona o passo ao contexto (sem salvar). Ignora se ele já foi registrado.</summary>
        public async Task<OrderTimelineEntry?> AddAsync(
            Guid tenantId, Guid orderId, OrderTimelineStep step, string? detail, DateTime occurredAt, CancellationToken ct
        )
        {
            if (await db.OrderTimeline.AnyAsync(e => e.OrderId == orderId && e.Step == step, ct))
                return null;

            var entry = OrderTimelineEntry.Create(tenantId, orderId, step, detail, occurredAt);
            db.OrderTimeline.Add(entry);
            return entry;
        }

        /// <summary>Envia o passo para as telas abertas. Chamar só depois do SaveChanges.</summary>
        public Task NotifyAsync(OrderTimelineEntry? entry) =>
            entry is null
                ? Task.CompletedTask
                : notifier.NotifyTimelineAsync(entry.TenantId, entry.OrderId, entry.Step.ToString(), entry.Detail, entry.OccurredAt);

        /// <summary>Atalho para os consumers que só registram o passo.</summary>
        public async Task RecordAsync<T>(ConsumeContext<T> context, Guid orderId, OrderTimelineStep step, string? detail = null)
            where T : class
        {
            var ct = context.CancellationToken;
            var order = await db.Orders.AsNoTracking()
                .Select(o => new { o.Id, o.TenantId })
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);
            if (order is null) return;

            var entry = await AddAsync(order.TenantId, order.Id, step, detail, OccurredAt(context), ct);
            await db.SaveChangesAsync(ct);
            await NotifyAsync(entry);
        }

        /// <summary>Hora em quem a mensagem foi enviada (não a hora em que foi consumida).</summary>
        public static DateTime OccurredAt(ConsumeContext context) => context.SentTime ?? DateTime.UtcNow;
    }

    public sealed class StockReservedTimelineConsumer(OrderTimelineRecorder timeline) : IConsumer<StockReserved>
    {
        public Task Consume(ConsumeContext<StockReserved> context) =>
            timeline.RecordAsync(context, context.Message.OrderId, OrderTimelineStep.StockReserved);
    }

    public sealed class StockReservationFailedTimelineConsumer(OrderTimelineRecorder timeline) : IConsumer<StockReservationFailed>
    {
        public Task Consume(ConsumeContext<StockReservationFailed> context) =>
            timeline.RecordAsync(context, context.Message.OrderId, OrderTimelineStep.StockReservationFailed, context.Message.Reason);
    }

    public sealed class PaymentRequestedTimelineConsumer(OrderTimelineRecorder timeline) : IConsumer<RequestPayment>
    {
        // o detalhe guarda o meio de pagamento: o front mostra "Aguardando Pix" quando for o caso
        public Task Consume(ConsumeContext<RequestPayment> context) =>
            timeline.RecordAsync(context, context.Message.OrderId, OrderTimelineStep.PaymentRequested, context.Message.Method);
    }

    public sealed class PaymentApprovedTimelineConsumer(OrderTimelineRecorder timeline) : IConsumer<PaymentApproved>
    {
        public Task Consume(ConsumeContext<PaymentApproved> context) =>
            timeline.RecordAsync(context, context.Message.OrderId, OrderTimelineStep.PaymentApproved);
    }

    public sealed class PaymentRejectedTimelineConsumer(OrderTimelineRecorder timeline) : IConsumer<PaymentRejected>
    {
        public Task Consume(ConsumeContext<PaymentRejected> context) =>
            timeline.RecordAsync(context, context.Message.OrderId, OrderTimelineStep.PaymentRejected, context.Message.Reason);
    }

    public sealed class StockConfirmedTimelineConsumer(OrderTimelineRecorder timeline) : IConsumer<ConfirmStock>
    {
        public Task Consume(ConsumeContext<ConfirmStock> context) =>
            timeline.RecordAsync(context, context.Message.OrderId, OrderTimelineStep.StockConfirmed);
    }

    public sealed class StockReleasedTimelineConsumer(OrderTimelineRecorder timeline) : IConsumer<ReleaseStock>
    {
        public Task Consume(ConsumeContext<ReleaseStock> context) =>
            timeline.RecordAsync(context, context.Message.OrderId, OrderTimelineStep.StockReleased);
    }
}
