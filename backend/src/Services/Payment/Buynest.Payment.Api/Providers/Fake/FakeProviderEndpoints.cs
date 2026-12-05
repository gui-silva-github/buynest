using System.Collections.Concurrent;
using Buynest.Contracts;
using Microsoft.Extensions.Options;

namespace Buynest.Payment.Api.Providers.Fake
{
    public sealed record FakeChargeBody(Guid OrderId, decimal Amount, string Method, string? PaymentToken);

    /// <param name="Status">approved | rejected | pending | canceled</param>
    public sealed record FakeCharge(string Reference, string Status, string? DeclineCode, string? PixCode, DateTime? ExpiresAt);

    /// <summary>
    /// SIMULADOR de provedor de pagamento (só com PaymentGateway:Provider = Fake). Fica fora do API Gateway:
    /// é uma "API externa" que o próprio Payment chama por HTTP, para exercitar o Polly sem conta em lugar nenhum.
    ///
    /// Regras:
    /// - 25% das chamadas falham com 503 (o Polly tenta de novo);
    /// - cartão com "Declined" no token é recusado (pm_card_chargeDeclined, ...InsufficientFunds, ...ExpiredCard);
    /// - valores acima de R$ 5.000 são recusados;
    /// - Pix fica pendente e "é pago" sozinho depois de PaymentGateway:FakePixApprovalSeconds.
    /// </summary>
    public static class FakeProviderEndpoints
    {
        public const string BasePath = "fake-provider/charges";
        public const decimal ApprovalLimit = 5000m;
        private const double FailureRate = 0.25;

        public static IEndpointRouteBuilder MapFakeProvider(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup(BasePath).WithTags("Fake provider").AllowAnonymous()
                .AddEndpointFilter(async (context, next) =>
                    Random.Shared.NextDouble() < FailureRate
                        ? Results.Problem("Falha simulada do provedor.", statusCode: StatusCodes.Status503ServiceUnavailable)
                        : await next(context));

            group.MapPost("/", (FakeChargeBody body, HttpRequest request, FakeProviderStore store, IOptions<PaymentGatewayOptions> options) =>
            {
                var key = request.Headers["Idempotency-Key"].ToString();
                if (string.IsNullOrEmpty(key)) return Results.BadRequest("Idempotency-Key obrigatório.");

                // mesma chave = mesma cobrança (é isso que torna o retry seguro)
                var charge = store.Charges.GetOrAdd(key, _ => Charge(body));
                return Results.Ok(store.Describe(charge.Reference, options.Value));
            });

            group.MapGet("/{reference}", (string reference, FakeProviderStore store, IOptions<PaymentGatewayOptions> options) =>
                store.Describe(reference, options.Value) is { } charge ? Results.Ok(charge) : Results.NotFound());

            group.MapPost("/{reference}/cancel", (string reference, FakeProviderStore store, IOptions<PaymentGatewayOptions> options) =>
            {
                var current = store.Describe(reference, options.Value);
                if (current is null) return Results.NotFound();
                if (current.Status == "pending") store.Canceled.TryAdd(reference, true);
                return Results.Ok(store.Describe(reference, options.Value));
            });

            group.MapPost("/{reference}/refund", (string reference, FakeProviderStore store) =>
            {
                store.Refunded.TryAdd(reference, true);
                return Results.Ok();
            });

            return app;
        }

        private static FakeProviderStore.StoredCharge Charge(FakeChargeBody body)
        {
            var now = DateTime.UtcNow;

            if (body.Method == PaymentMethods.Pix)
                return new(FakeProviderStore.PixReference(body.OrderId, now), "pending", null);

            var reference = $"fake_ch_{body.OrderId:N}";
            var token = body.PaymentToken ?? string.Empty;

            if (token.Contains("Declined", StringComparison.OrdinalIgnoreCase))
            {
                var code = token.Contains("InsufficientFunds", StringComparison.OrdinalIgnoreCase) ? "insufficient_funds"
                    : token.Contains("ExpiredCard", StringComparison.OrdinalIgnoreCase) ? "expired_card"
                    : "card_declined";
                return new(reference, "rejected", code);
            }

            return body.Amount > ApprovalLimit
                ? new(reference, "rejected", "amount_too_large")
                : new(reference, "approved", null);
        }
    }

    /// <summary>
    /// "Banco de dados" do simulador, em memória. A referência do Pix carrega a hora da criação, então
    /// o status do Pix continua correto mesmo depois de reiniciar o serviço.
    /// </summary>
    public sealed class FakeProviderStore
    {
        public sealed record StoredCharge(string Reference, string Status, string? DeclineCode);

        public ConcurrentDictionary<string, StoredCharge> Charges { get; } = new();
        public ConcurrentDictionary<string, bool> Canceled { get; } = new();
        public ConcurrentDictionary<string, bool> Refunded { get; } = new();

        private const string PixPrefix = "fake_pix_";

        public static string PixReference(Guid orderId, DateTime createdAt) =>
            $"{PixPrefix}{orderId:N}_{new DateTimeOffset(createdAt).ToUnixTimeMilliseconds()}";

        public FakeCharge? Describe(string reference, PaymentGatewayOptions options)
        {
            if (reference.StartsWith(PixPrefix, StringComparison.Ordinal))
                return DescribePix(reference, options);

            var stored = Charges.Values.FirstOrDefault(c => c.Reference == reference);
            return stored is null ? null : new FakeCharge(stored.Reference, stored.Status, stored.DeclineCode, null, null);
        }

        private FakeCharge? DescribePix(string reference, PaymentGatewayOptions options)
        {
            var parts = reference[PixPrefix.Length..].Split('_');
            if (parts.Length != 2 || !long.TryParse(parts[1], out var unix)) return null;

            var createdAt = DateTimeOffset.FromUnixTimeMilliseconds(unix).UtcDateTime;
            var paid = DateTime.UtcNow >= createdAt.AddSeconds(options.FakePixApprovalSeconds);
            var status = Canceled.ContainsKey(reference) ? "canceled" : paid ? "approved" : "pending";

            // BR Code de mentira, só para o front ter o que exibir
            var pixCode = $"00020126580014BR.GOV.BCB.PIX0136buynest-fake-{parts[0]}5204000053039865802BR5907BUYNEST6009SAO PAULO6304FAKE";
            return new FakeCharge(reference, status, null, status == "pending" ? pixCode : null,
                createdAt + options.PendingTimeout);
        }
    }
}
