using Buynest.Payment.Api.Domain;
using Buynest.Payment.Api.Persistence;
using Buynest.Payment.Api.Providers;
using Buynest.Payment.Api.Providers.Stripe;
using Buynest.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Buynest.Payment.Api.Features.Checkout
{
    /// <summary>Cartões de teste do Stripe: funcionam direto na API em modo teste, e o simulador Fake entende os mesmos.</summary>
    public sealed record TestCard(string Token, string Label, string Outcome);

    public sealed record CheckoutConfigResponse(string Provider, string? PublishableKey, string Currency, bool TestMode,
        IReadOnlyList<TestCard> TestCards);

    public sealed record OrderPaymentResponse(
        Guid Id, Guid OrderId, decimal Amount, string Method, string Provider, PaymentStatus Status,
        string? FailureReason, DateTime CreatedAt, DateTime? UpdatedAt, DateTime? ExpiresAt,
        PaymentInstructions? Instructions);

    /// <summary>
    /// FATIA "checkout": o que o front precisa para cobrar e para acompanhar a cobrança.
    /// - GET config: provedor ativo, chave pública do Stripe e os cartões de teste;
    /// - GET orders/{orderId}: o pagamento do pedido e, se estiver pendente, o que falta fazer
    ///   (QR Code / copia e cola do Pix ou client_secret do 3D Secure), consultado no provedor na hora.
    /// </summary>
    public static class CheckoutEndpoints
    {
        private static readonly IReadOnlyList<TestCard> TestCards =
        [
            new("pm_card_visa", "Visa •••• 4242", "approved"),
            new("pm_card_chargeDeclined", "Visa •••• 0002", "declined"),
            new("pm_card_chargeDeclinedInsufficientFunds", "Visa •••• 9995", "insufficient_funds"),
            new("pm_card_chargeDeclinedExpiredCard", "Visa •••• 0069", "expired_card")
        ];

        public static IEndpointRouteBuilder MapCheckout(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/payments").WithTags("Payments").RequireAuthorization();

            group.MapGet("/checkout/config", (IOptions<PaymentGatewayOptions> gateway, IOptions<StripeSettings> stripe) =>
            {
                var isStripe = gateway.Value.IsStripe;
                var testMode = !isStripe || !stripe.Value.IsLiveMode;
                return new CheckoutConfigResponse(
                    isStripe ? PaymentGatewayOptions.Stripe : PaymentGatewayOptions.Fake,
                    isStripe && !string.IsNullOrEmpty(stripe.Value.PublishableKey) ? stripe.Value.PublishableKey : null,
                    stripe.Value.Currency,
                    testMode,
                    testMode ? TestCards : []);
            });

            group.MapGet("/orders/{orderId:guid}", async (
                Guid orderId, PaymentDbContext db, IPaymentGateway gateway, IOptions<PaymentGatewayOptions> options,
                ILoggerFactory loggers, CancellationToken ct) =>
            {
                // o filtro global do DbContext garante que só vem pagamento do tenant do token
                var payment = await db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.OrderId == orderId, ct)
                    ?? throw new NotFoundException("Pagamento do pedido", orderId);

                PaymentInstructions? instructions = null;
                if (payment.IsPending && payment.ProviderReference is not null)
                {
                    try
                    {
                        instructions = await gateway.GetInstructionsAsync(payment.ProviderReference, ct);
                    }
                    catch (PaymentProviderUnavailableException ex)
                    {
                        // a tela continua funcionando sem o QR Code; o front pode tentar de novo
                        loggers.CreateLogger(nameof(CheckoutEndpoints))
                            .LogWarning("Instruções do pagamento {PaymentId} indisponíveis: {Message}", payment.Id, ex.Message);
                    }
                }

                return new OrderPaymentResponse(payment.Id, payment.OrderId, payment.Amount, payment.Method, payment.Provider,
                    payment.Status, payment.FailureReason, payment.CreatedAt, payment.UpdatedAt,
                    payment.IsPending ? payment.CreatedAt + options.Value.PendingTimeout : null,
                    instructions);
            });

            return app;
        }
    }
}
