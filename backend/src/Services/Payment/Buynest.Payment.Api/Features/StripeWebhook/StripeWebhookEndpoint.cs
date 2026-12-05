using Buynest.Payment.Api.Domain;
using Buynest.Payment.Api.Persistence;
using Buynest.Payment.Api.Providers;
using Buynest.Payment.Api.Providers.Stripe;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;

namespace Buynest.Payment.Api.Features.StripeWebhook
{
    /// <summary>
    /// FATIA "webhook do Stripe": o Stripe avisa quando um PaymentIntent pendente (Pix, 3D Secure) foi decidido.
    /// - Autenticidade: assinatura Stripe-Signature (HMAC com o whsec_...). Sem ela, qualquer um aprovaria pedidos.
    /// - Idempotência: o Stripe reenvia eventos; cada event.Id é processado uma única vez (processed_webhooks).
    /// - Respostas: 2xx = "recebido"; qualquer outra coisa faz o Stripe tentar de novo mais tarde.
    /// </summary>
    public static class StripeWebhookEndpoint
    {
        public const string Path = "/api/payments/webhooks/stripe";

        private static readonly HashSet<string> HandledEvents =
        [
            EventTypes.PaymentIntentSucceeded,
            EventTypes.PaymentIntentPaymentFailed,
            EventTypes.PaymentIntentCanceled
        ];

        public static IEndpointRouteBuilder MapStripeWebhook(this IEndpointRouteBuilder app)
        {
            app.MapPost(Path, HandleAsync)
                .AllowAnonymous() // quem chama é o Stripe, não um usuário: a autenticação é a assinatura
                .WithTags("Payments")
                .ExcludeFromDescription();
            return app;
        }

        private static async Task<IResult> HandleAsync(
            HttpRequest request,
            PaymentDbContext db,
            IPaymentGateway gateway,
            IPublishEndpoint publish,
            IOptions<StripeSettings> settings,
            IOptions<PaymentGatewayOptions> gatewayOptions,
            ILoggerFactory loggerFactory,
            CancellationToken ct)
        {
            var logger = loggerFactory.CreateLogger(nameof(StripeWebhookEndpoint));

            if (!gatewayOptions.Value.IsStripe || !settings.Value.WebhookEnabled)
                return Results.NotFound();

            // a assinatura é calculada sobre o corpo EXATO: lê o texto cru, antes de qualquer desserialização
            var json = await new StreamReader(request.Body).ReadToEndAsync(ct);

            Stripe.Event stripeEvent;
            try
            {
                stripeEvent = EventUtility.ConstructEvent(json, request.Headers["Stripe-Signature"], settings.Value.WebhookSecret,
                    throwOnApiVersionMismatch: false);
            }
            catch (StripeException ex)
            {
                logger.LogWarning("Webhook do Stripe com assinatura inválida: {Message}", ex.Message);
                return Results.BadRequest();
            }

            if (!HandledEvents.Contains(stripeEvent.Type) || stripeEvent.Data.Object is not PaymentIntent intent)
                return Results.Ok(); // evento que não nos interessa: confirma para o Stripe não reenviar

            if (await db.ProcessedWebhooks.AnyAsync(w => w.IdempotencyKey == stripeEvent.Id, ct))
                return Results.Ok(); // reenvio de um evento já processado

            var payment = await FindPaymentAsync(db, intent, ct);
            if (payment is null)
            {
                // o consumer ainda não gravou o pagamento (corrida): 404 faz o Stripe reenviar depois
                logger.LogInformation("Webhook {EventId}: pagamento do PaymentIntent {Intent} ainda não existe.", stripeEvent.Id, intent.Id);
                return Results.NotFound();
            }

            var result = StripePaymentGateway.Map(intent);

            if (payment.IsPending)
            {
                await PaymentOutcome.ApplyAsync(payment, result, publish, ct);
            }
            else if (payment.Status == PaymentStatus.Rejected && result.Status == GatewayStatus.Approved)
            {
                // o dinheiro entrou DEPOIS que desistimos (ex.: provedor instável e o pedido já foi cancelado):
                // compensação = estornar. A IdempotencyKey do estorno evita estorno duplo se este webhook repetir.
                logger.LogWarning("Pagamento {PaymentId} aprovado no Stripe depois de recusado aqui; estornando {Intent}.",
                    payment.Id, intent.Id);
                await gateway.RefundAsync(intent.Id, ct);
            }

            db.ProcessedWebhooks.Add(new ProcessedWebhook
            {
                IdempotencyKey = stripeEvent.Id,
                PaymentId = payment.Id,
                ProcessedAt = DateTime.UtcNow
            });

            // pagamento + evento para a saga (Outbox) + marca de idempotência: tudo na mesma transação.
            // Se a reconciliação mexeu no mesmo pagamento ao mesmo tempo, o xmin acusa conflito (409) e o Stripe reenvia.
            await db.SaveChangesAsync(ct);

            logger.LogInformation("Webhook {EventType} {EventId}: pagamento {PaymentId} agora {Status}.",
                stripeEvent.Type, stripeEvent.Id, payment.Id, payment.Status);
            return Results.Ok();
        }

        private static async Task<Domain.Payment?> FindPaymentAsync(PaymentDbContext db, PaymentIntent intent, CancellationToken ct)
        {
            var payment = await db.Payments.FirstOrDefaultAsync(p => p.ProviderReference == intent.Id, ct);
            if (payment is not null) return payment;

            // o pagamento pode ter sido recusado antes de receber a referência (provedor fora do ar): usa o metadata
            return intent.Metadata is not null
                && intent.Metadata.TryGetValue(StripePaymentGateway.MetadataKeys.OrderId, out var orderIdText)
                && Guid.TryParse(orderIdText, out var orderId)
                    ? await db.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId, ct)
                    : null;
        }
    }
}
