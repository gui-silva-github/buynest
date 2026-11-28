using Buynest.BuildingBlocks.Auth;
using Buynest.Inventory.Api.Application.Ports.In;
using Buynest.Inventory.Api.Application.Ports.Out;
using Buynest.Inventory.Api.Domain;
using Buynest.SharedKernel.Exceptions;
using Buynest.SharedKernel.Paging;
using Buynest.SharedKernel.Tenancy;
using FluentValidation;

namespace Buynest.Inventory.Api.Adapters.In.Http
{
    public record RegisterMovementBody(MovementType Type, int Quantity, string? Reason);
    public record SetMinimumBody(int MinimumQuantity);

    public sealed class RegisterMovementBodyValidator : AbstractValidator<RegisterMovementBody>
    {
        public RegisterMovementBodyValidator()
        {
            RuleFor(x => x.Type).Must(t => t is MovementType.Entry or MovementType.Exit or MovementType.Adjustment)
                .WithMessage("Tipo deve ser Entrada, Saída ou Ajuste.");
            RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0);
            RuleFor(x => x.Quantity).GreaterThan(0).When(x => x.Type != MovementType.Adjustment);
            RuleFor(x => x.Reason).MaximumLength(300);
        }
    }

    /// <summary>ADAPTER DE ENTRADA (HTTP) com Minimal APIs.</summary>
    public static class InventoryEndpoints
    {
        public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/inventory").WithTags("Inventory").RequireAuthorization();

            group.MapGet("/", (IInventoryQueries queries, int pageIndex = 1, int pageSize = 10, string? search = null, bool? belowMinimum = null, CancellationToken ct = default) =>
                queries.ListAsync(new PagedRequest(pageIndex, pageSize, search), belowMinimum, ct));

            group.MapGet("/{productId:guid}", async (Guid productId, IInventoryQueries queries, CancellationToken ct) =>
                await queries.GetByProductIdAsync(productId, ct) ?? throw new NotFoundException("Item de estoque", productId));

            group.MapGet("/{productId:guid}/movements", (Guid productId, IInventoryQueries queries, int pageIndex = 1, int pageSize = 10, CancellationToken ct = default) =>
                queries.ListMovementsAsync(productId, new PagedRequest(pageIndex, pageSize), ct));

            group.MapPost("/{productId:guid}/movements", async (
                Guid productId, RegisterMovementBody body, IValidator<RegisterMovementBody> validator, IStockManagementUseCase stock, ITenantContext user, CancellationToken ct
            ) =>
            {
                await validator.ValidateAndThrowAsync(body, ct);
                await stock.RegisterMovementAsync(new RegisterMovementInput(productId, body.Type, body.Quantity, body.Reason), user.UserName, ct);
                return Results.NoContent();
            });

            group.MapPut("/{productId:guid}/minimum", async (
                Guid productId, SetMinimumBody body, IStockManagementUseCase stock, CancellationToken ct
            ) =>
            {
                await stock.SetMinimumAsync(productId, body.MinimumQuantity, ct);
                return Results.NoContent();
            })
            .RequireAuthorization(Policies.AdminOnly); // operador movimenta estoque, mas não define o mínimo

            return app;
        }
    }
}
