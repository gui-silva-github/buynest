using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Buynest.Ordering.Api.Saga
{
    /// <summary>Mapeamento EF Core da tabela da saga (uma linha por pedido).</summary>
    public sealed class OrderStateMap : SagaClassMap<OrderState>
    {
        protected override void Configure(EntityTypeBuilder<OrderState> entity, ModelBuilder model)
        {
            entity.ToTable("order_sagas");
            entity.Property(x => x.CurrentState).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.Property(x => x.PaymentMethod).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PaymentToken).HasMaxLength(100);
            entity.Property(x => x.FailureReason).HasMaxLength(500);
            entity.HasIndex(x => x.TenantId);
        }
    }
}
