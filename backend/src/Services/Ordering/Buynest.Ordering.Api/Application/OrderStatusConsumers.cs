using Buynest.Contracts;
using Buynest.Ordering.Api.Domain;
using Buynest.Ordering.Api.Infrastructure;
using Buynest.Ordering.Api.Realtime;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Buynest.Ordering.Api.Application
{
    /// <summary>A saga decide; estes consumers atualizam o "read model" do pedido e avisam o front via SignalR.</summary>
    public sealed class OrderConfirmedConsumer(OrderingDbContext db, IOrderNotifier notifier, OrderTimelineRecorder timeline) : IConsumer<OrderConfirmed>
    {
        public async Task Consume(ConsumeContext<OrderConfirmed> context)
        {
            var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == context.Message.OrderId, context.CancellationToken);
            if (order is null) return;

            order.Confirm();
            var entry = await timeline.AddAsync(order.TenantId, order.Id, OrderTimelineStep.OrderConfirmed, null,
                OrderTimelineRecorder.OccurredAt(context), context.CancellationToken);
            await db.SaveChangesAsync(context.CancellationToken);

            await timeline.NotifyAsync(entry);
            await notifier.NotifyAsync(order.TenantId, order.Id, order.Number, order.Status.ToString(), null);
        }
    }

    public sealed class OrderCancelledConsumer(OrderingDbContext db, IOrderNotifier notifier, OrderTimelineRecorder timeline) : IConsumer<OrderCancelled>
    {
        public async Task Consume(ConsumeContext<OrderCancelled> context)
        {
            var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == context.Message.OrderId, context.CancellationToken);
            if (order is null) return;

            order.Cancel(context.Message.Reason);
            var entry = await timeline.AddAsync(order.TenantId, order.Id, OrderTimelineStep.OrderCancelled, order.CancelReason,
                OrderTimelineRecorder.OccurredAt(context), context.CancellationToken);
            await db.SaveChangesAsync(context.CancellationToken);

            await timeline.NotifyAsync(entry);
            await notifier.NotifyAsync(order.TenantId, order.Id, order.Number, order.Status.ToString(), order.CancelReason);
        }
    }
}
