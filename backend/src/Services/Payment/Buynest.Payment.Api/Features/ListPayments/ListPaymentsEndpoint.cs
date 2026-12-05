using Buynest.BuildingBlocks.Persistence;
using Buynest.Payment.Api.Domain;
using Buynest.Payment.Api.Persistence;
using Buynest.SharedKernel.Paging;
using Microsoft.EntityFrameworkCore;

namespace Buynest.Payment.Api.Features.ListPayments
{
    public sealed record PaymentListItem(
        Guid Id, Guid OrderId, decimal Amount, string Method, string Provider, PaymentStatus Status,
        string? ProviderReference, string? FailureReason, DateTime CreatedAt, DateTime? UpdatedAt);

    /// <summary>FATIA "listar pagamentos": consulta paginada do backoffice (mesmo formato de paginação dos outros serviços).</summary>
    public static class ListPaymentsEndpoint
    {
        public static IEndpointRouteBuilder MapListPayments(this IEndpointRouteBuilder app)
        {
            app.MapGet("/api/payments", (
                PaymentDbContext db,
                int pageIndex = 1, int pageSize = 10, string? search = null,
                PaymentStatus? status = null, string? method = null,
                CancellationToken ct = default) =>
            {
                var page = new PagedRequest(pageIndex, pageSize, search);
                var query = db.Payments.AsNoTracking(); // filtrado pelo tenant do token (query filter)

                if (status is not null) query = query.Where(p => p.Status == status);
                if (!string.IsNullOrWhiteSpace(method)) query = query.Where(p => p.Method == method);
                if (!string.IsNullOrWhiteSpace(page.Search))
                {
                    var term = page.Search.Trim();
                    // busca pelo Id do pedido (inteiro) ou pela referência do provedor (pi_..., fake_...)
                    query = Guid.TryParse(term, out var orderId)
                        ? query.Where(p => p.OrderId == orderId)
                        : query.Where(p => p.ProviderReference != null && EF.Functions.ILike(p.ProviderReference, $"%{term}%"));
                }

                return query.OrderByDescending(p => p.CreatedAt)
                    .Select(p => new PaymentListItem(p.Id, p.OrderId, p.Amount, p.Method, p.Provider, p.Status,
                        p.ProviderReference, p.FailureReason, p.CreatedAt, p.UpdatedAt))
                    .ToPagedResultAsync(page, ct);
            })
            .WithTags("Payments")
            .RequireAuthorization();

            return app;
        }
    }
}
