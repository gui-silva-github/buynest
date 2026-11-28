using Buynest.Inventory.Api.Application.Ports.In;
using Buynest.Inventory.Api.Application.Ports.Out;
using Buynest.Inventory.Api.Domain;
using Buynest.SharedKernel.Exceptions;

namespace Buynest.Inventory.Api.Application.UseCases
{
    public sealed class StockManagementService(IStockRepository repository) : IStockManagementUseCase
    {
        public async Task RegisterProductAsync(Guid tenantId, Guid productId, string sku, string name, CancellationToken ct = default)
        {
            // idempotente: se a mensagem chegar 2x, não duplica
            if (await repository.GetByProductIdAsync(productId, ct) is not null) return;

            repository.Add(StockItem.Create(tenantId, productId, sku, name));
            await repository.SaveChangesAsync(ct);
        }

        public async Task RemoveProductAsync(Guid productId, CancellationToken ct = default)
        {
            var item = await repository.GetByProductIdAsync(productId, ct);
            if (item is null) return;

            if (item.QuantityReserved > 0)
                throw new BusinessRuleException("has_reservations", "Produto com reservas em andamento.");

            repository.Remove(item);
            await repository.SaveChangesAsync(ct);
        }

        public async Task RegisterMovementAsync(RegisterMovementInput input, string? user, CancellationToken ct = default)
        {
            var item = await repository.GetByProductIdAsync(input.ProductId, ct)
                ?? throw new NotFoundException("Item de estoque", input.ProductId);

            // Strategy simples por tipo de movimentação manual
            switch (input.Type)
            {
                case MovementType.Entry: item.RegisterEntry(input.Quantity, input.Reason, user); break;
                case MovementType.Exit: item.RegisterExit(input.Quantity, input.Reason, user); break;
                case MovementType.Adjustment: item.Adjust(input.Quantity, input.Reason, user); break;
                default:
                    throw new BusinessRuleException("invalid_movement", "Somente Entrada, Saída ou Ajuste podem ser lançados manualmente.");
            }

            await repository.SaveChangesAsync(ct);
        }

        public async Task SetMinimumAsync(Guid productId, int minimumQuantity, CancellationToken ct = default)
        {
            var item = await repository.GetByProductIdAsync(productId, ct)
                ?? throw new NotFoundException("Item de estoque", productId);
            item.SetMinimumQuantity(minimumQuantity);
            await repository.SaveChangesAsync(ct);
        }
    }
}
