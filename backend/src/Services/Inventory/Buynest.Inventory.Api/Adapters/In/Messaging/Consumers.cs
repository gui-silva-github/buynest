using Buynest.Contracts;
using Buynest.Inventory.Api.Application.Ports.In;
using MassTransit;

namespace Buynest.Inventory.Api.Adapters.In.Messaging
{
    // ADAPTERS DE ENTRADA (RabbitMQ): traduzem mensagens em chamadas às portas de entrada.
    public sealed class ProductCreatedConsumer(IStockManagementUseCase stock) : IConsumer<ProductCreated>
    {
        public Task Consume(ConsumeContext<ProductCreated> context) =>
            stock.RegisterProductAsync(context.Message.TenantId, context.Message.ProductId,
                context.Message.Sku, context.Message.Name, context.CancellationToken);
    }

    public sealed class ProductDeletedConsumer(IStockManagementUseCase stock) : IConsumer<ProductDeleted>
    {
        public Task Consume(ConsumeContext<ProductDeleted> context) =>
            stock.RemoveProductAsync(context.Message.ProductId, context.CancellationToken);
    }

    public sealed class ReserveStockConsumer(IStockReservationUseCase reservations) : IConsumer<ReserveStock>
    {
        public async Task Consume(ConsumeContext<ReserveStock> context)
        {
            var result = await reservations.ReserveAsync(context.Message.OrderId, context.Message.Lines, context.CancellationToken);

            if (result.Success)
                await context.Publish(new StockReserved(context.Message.OrderId));
            else
                await context.Publish(new StockReservationFailed(context.Message.OrderId, result.Reason ?? "Estoque insuficiente."));
        }
    }

    public sealed class ReleaseStockConsumer(IStockReservationUseCase reservations) : IConsumer<ReleaseStock>
    {
        public Task Consume(ConsumeContext<ReleaseStock> context) =>
            reservations.ReleaseAsync(context.Message.OrderId, context.CancellationToken);
    }

    public sealed class ConfirmStockConsumer(IStockReservationUseCase reservations) : IConsumer<ConfirmStock>
    {
        public Task Consume(ConsumeContext<ConfirmStock> context) =>
            reservations.ConfirmAsync(context.Message.OrderId, context.CancellationToken);
    }
}
