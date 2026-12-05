using System.Net;
using Polly;

namespace Buynest.Payment.Api.Providers.Fake
{
    /// <summary>
    /// ADAPTER (cliente HTTP) do simulador. O HttpClient tem o handler de resiliência padrão
    /// (retry exponencial, circuit breaker e timeout), registrado no ProviderRegistration.
    /// </summary>
    public sealed class FakePaymentGateway(HttpClient http) : IPaymentGateway
    {
        public string Name => PaymentGatewayOptions.Fake;

        public async Task<GatewayResult> ChargeAsync(ChargeRequest request, CancellationToken ct = default)
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, FakeProviderEndpoints.BasePath)
            {
                Content = JsonContent.Create(new FakeChargeBody(request.OrderId, request.Amount, request.Method, request.PaymentToken))
            };
            // como no Stripe: a chave depende só do pedido, então o retry do Polly não cobra duas vezes
            message.Headers.Add("Idempotency-Key", $"charge-order-{request.OrderId}");

            var charge = await SendAsync(message, ct)
                ?? throw new PaymentProviderUnavailableException("Resposta vazia do provedor.");
            return Map(charge);
        }

        public async Task<GatewayResult> GetStatusAsync(string providerReference, CancellationToken ct = default) =>
            await GetAsync(providerReference, ct) is { } charge
                ? Map(charge)
                : GatewayResult.Rejected("Cobrança não encontrada no provedor.", providerReference);

        public async Task<GatewayResult> CancelAsync(string providerReference, string reason, CancellationToken ct = default)
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, $"{FakeProviderEndpoints.BasePath}/{providerReference}/cancel");
            var charge = await SendAsync(message, ct);
            return charge is null ? GatewayResult.Rejected(reason, providerReference) : Map(charge, reason);
        }

        public async Task RefundAsync(string providerReference, CancellationToken ct = default)
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, $"{FakeProviderEndpoints.BasePath}/{providerReference}/refund");
            await SendAsync(message, ct);
        }

        public async Task<PaymentInstructions?> GetInstructionsAsync(string providerReference, CancellationToken ct = default) =>
            await GetAsync(providerReference, ct) is { Status: "pending", PixCode: { } code } charge
                ? new PaymentInstructions(null, new PixInstructions(code, null, charge.ExpiresAt))
                : null;

        private static GatewayResult Map(FakeCharge charge, string? cancelReason = null) => charge.Status switch
        {
            "approved" => GatewayResult.Approved(charge.Reference),
            "pending" => GatewayResult.Pending(charge.Reference),
            "canceled" => GatewayResult.Rejected(cancelReason ?? DeclineReasons.Expired, charge.Reference),
            _ => GatewayResult.Rejected(DeclineReasons.Translate(charge.DeclineCode), charge.Reference)
        };

        private async Task<FakeCharge?> GetAsync(string reference, CancellationToken ct)
        {
            using var message = new HttpRequestMessage(HttpMethod.Get, $"{FakeProviderEndpoints.BasePath}/{reference}");
            return await SendAsync(message, ct);
        }

        /// <summary>404 vira null; falha que sobrou depois do Polly vira PaymentProviderUnavailableException.</summary>
        private async Task<FakeCharge?> SendAsync(HttpRequestMessage message, CancellationToken ct)
        {
            try
            {
                using var response = await http.SendAsync(message, ct);
                if (response.StatusCode == HttpStatusCode.NotFound) return null;
                response.EnsureSuccessStatusCode();
                return response.Content.Headers.ContentLength == 0
                    ? null
                    : await response.Content.ReadFromJsonAsync<FakeCharge>(ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or ExecutionRejectedException
                || (ex is TaskCanceledException && !ct.IsCancellationRequested))
            {
                // ExecutionRejectedException = circuit breaker aberto ou timeout do Polly
                throw new PaymentProviderUnavailableException("Provedor de pagamento indisponível.", ex);
            }
        }
    }
}
