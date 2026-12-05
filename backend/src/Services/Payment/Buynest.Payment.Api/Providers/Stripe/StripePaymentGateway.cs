using System.Net;
using Buynest.Contracts;
using Microsoft.Extensions.Options;
using Stripe;

namespace Buynest.Payment.Api.Providers.Stripe
{
    /// <summary>
    /// ADAPTER do Stripe: cada pedido vira um PaymentIntent.
    /// - Cartão: o front manda só o PaymentMethod ("pm_..."); confirmamos na hora. 3D Secure deixa pendente.
    /// - Pix: o PaymentIntent fica pendente com um QR Code; o pagamento chega depois por webhook (ou reconciliação).
    /// </summary>
    public sealed class StripePaymentGateway(
        StripeClient client,
        IOptions<StripeSettings> stripeOptions,
        IOptions<PaymentGatewayOptions> gatewayOptions,
        ILogger<StripePaymentGateway> logger
    ) : IPaymentGateway
    {
        private readonly PaymentIntentService _intents = new(client);
        private readonly RefundService _refunds = new(client);
        private readonly StripeSettings _stripe = stripeOptions.Value;

        public string Name => PaymentGatewayOptions.Stripe;

        public async Task<GatewayResult> ChargeAsync(ChargeRequest request, CancellationToken ct = default)
        {
            var options = new PaymentIntentCreateOptions
            {
                Amount = ToMinorUnits(request.Amount),
                Currency = _stripe.Currency,
                Confirm = true,
                Description = $"Buynest - pedido {request.OrderId}",
                // só dados NÃO sensíveis; e nada que mude entre tentativas (a IdempotencyKey exige os mesmos parâmetros)
                Metadata = new Dictionary<string, string>
                {
                    [MetadataKeys.OrderId] = request.OrderId.ToString(),
                    [MetadataKeys.TenantId] = request.TenantId.ToString()
                }
            };

            if (request.Method == PaymentMethods.Pix)
            {
                options.PaymentMethodTypes = ["pix"];
                options.PaymentMethodData = new PaymentIntentPaymentMethodDataOptions { Type = "pix" };
                options.PaymentMethodOptions = new PaymentIntentPaymentMethodOptionsOptions
                {
                    Pix = new PaymentIntentPaymentMethodOptionsPixOptions
                    {
                        ExpiresAfterSeconds = (long)gatewayOptions.Value.PendingTimeout.TotalSeconds
                    }
                };
            }
            else
            {
                // só cartão: sem métodos com redirecionamento, então não precisa de return_url
                options.PaymentMethodTypes = ["card"];
                options.PaymentMethod = request.PaymentToken;
            }

            try
            {
                var intent = await _intents.CreateAsync(options, IdempotentRequest($"charge-order-{request.OrderId}"), ct);
                return Map(intent);
            }
            catch (StripeException ex) when (ex.StripeError?.Type == "card_error")
            {
                // recusa do emissor: o Stripe responde 402 e o PaymentIntent fica em "requires_payment_method"
                return GatewayResult.Rejected(DeclineReasons.Translate(ex.StripeError.DeclineCode ?? ex.StripeError.Code),
                    ex.StripeError.PaymentIntent?.Id);
            }
            catch (StripeException ex) when (!IsTransient(ex))
            {
                // erro de requisição (ex.: Pix não habilitado na conta, token inválido): tentar de novo não resolve
                logger.LogWarning("Stripe recusou a cobrança do pedido {OrderId}: {Code} {Message}",
                    request.OrderId, ex.StripeError?.Code, ex.Message);
                return GatewayResult.Rejected(DeclineReasons.Generic, ex.StripeError?.PaymentIntent?.Id);
            }
            catch (Exception ex) when (IsTransient(ex, ct))
            {
                throw new PaymentProviderUnavailableException("Stripe indisponível.", ex);
            }
        }

        public async Task<GatewayResult> GetStatusAsync(string providerReference, CancellationToken ct = default)
        {
            try
            {
                return Map(await _intents.GetAsync(providerReference, cancellationToken: ct));
            }
            catch (Exception ex) when (IsTransient(ex, ct))
            {
                throw new PaymentProviderUnavailableException("Stripe indisponível.", ex);
            }
        }

        public async Task<GatewayResult> CancelAsync(string providerReference, string reason, CancellationToken ct = default)
        {
            try
            {
                var intent = await _intents.CancelAsync(providerReference,
                    new PaymentIntentCancelOptions { CancellationReason = "abandoned" },
                    IdempotentRequest($"cancel-{providerReference}"), ct);
                return Map(intent, reason);
            }
            catch (StripeException ex) when (!IsTransient(ex))
            {
                // não dá para cancelar (ex.: foi pago agora há pouco): vale o estado real
                logger.LogInformation("PaymentIntent {Reference} não pôde ser cancelado ({Message}); consultando o estado.",
                    providerReference, ex.Message);
                var current = await GetStatusAsync(providerReference, ct);
                return current.Status == GatewayStatus.Pending ? GatewayResult.Rejected(reason, providerReference) : current;
            }
            catch (Exception ex) when (IsTransient(ex, ct))
            {
                throw new PaymentProviderUnavailableException("Stripe indisponível.", ex);
            }
        }

        public async Task RefundAsync(string providerReference, CancellationToken ct = default)
        {
            try
            {
                await _refunds.CreateAsync(new RefundCreateOptions { PaymentIntent = providerReference },
                    IdempotentRequest($"refund-{providerReference}"), ct);
            }
            catch (Exception ex) when (IsTransient(ex, ct))
            {
                throw new PaymentProviderUnavailableException("Stripe indisponível.", ex);
            }
        }

        public async Task<PaymentInstructions?> GetInstructionsAsync(string providerReference, CancellationToken ct = default)
        {
            PaymentIntent intent;
            try
            {
                intent = await _intents.GetAsync(providerReference, cancellationToken: ct);
            }
            catch (Exception ex) when (IsTransient(ex, ct))
            {
                throw new PaymentProviderUnavailableException("Stripe indisponível.", ex);
            }

            if (intent.Status != "requires_action" || intent.NextAction is null) return null;

            var pix = intent.NextAction.PixDisplayQrCode;
            return pix is null
                ? new PaymentInstructions(intent.ClientSecret, null)
                : new PaymentInstructions(null, new PixInstructions(pix.Data, pix.ImageUrlPng,
                    pix.ExpiresAt == default ? null : pix.ExpiresAt));
        }

        /// <summary>
        /// Status do PaymentIntent -> decisão do Buynest. Público porque o webhook usa o mesmo mapeamento.
        /// https://docs.stripe.com/payments/paymentintents/lifecycle
        /// </summary>
        public static GatewayResult Map(PaymentIntent intent, string? cancelReason = null) => intent.Status switch
        {
            "succeeded" => GatewayResult.Approved(intent.Id),
            "canceled" => GatewayResult.Rejected(cancelReason ?? DeclineReasons.Expired, intent.Id),
            // a tentativa falhou e o Stripe espera outro meio de pagamento: para nós, recusado
            "requires_payment_method" => GatewayResult.Rejected(
                DeclineReasons.Translate(intent.LastPaymentError?.DeclineCode ?? intent.LastPaymentError?.Code), intent.Id),
            // requires_action (3D Secure / QR Code do Pix), processing, requires_confirmation, requires_capture
            _ => GatewayResult.Pending(intent.Id)
        };

        /// <summary>O Stripe trabalha em centavos (menor unidade da moeda).</summary>
        public static long ToMinorUnits(decimal amount) => (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

        /// <summary>
        /// Mesma chave = mesma resposta: um retry (do SDK, do MassTransit ou de uma reentrega) nunca cobra duas vezes.
        /// A chave depende só do pedido, não do Id do pagamento, que poderia mudar entre tentativas.
        /// </summary>
        private static RequestOptions IdempotentRequest(string key) => new() { IdempotencyKey = key };

        private static bool IsTransient(StripeException ex) =>
            ex.HttpStatusCode is HttpStatusCode.TooManyRequests || (int)ex.HttpStatusCode >= 500 || ex.HttpStatusCode == 0
            || ex.StripeError?.Type == "api_error";

        private static bool IsTransient(Exception ex, CancellationToken ct) => ex switch
        {
            StripeException stripe => IsTransient(stripe),
            HttpRequestException => true,
            TaskCanceledException => !ct.IsCancellationRequested, // timeout, não cancelamento nosso
            _ => false
        };

        public static class MetadataKeys
        {
            public const string OrderId = "order_id";
            public const string TenantId = "tenant_id";
        }
    }
}
