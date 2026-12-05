using Buynest.Contracts;
using Buynest.Payment.Api.Persistence;
using Buynest.Payment.Api.Providers;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using PaymentEntity = Buynest.Payment.Api.Domain.Payment;

namespace Buynest.Payment.Api.Features.ProcessPayment
{
    /// <summary>
    /// FATIA "processar pagamento": a saga manda RequestPayment, este consumer cobra no provedor e responde
    /// PaymentApproved / PaymentRejected. Se ficar pendente (Pix, 3D Secure), não responde agora: quem decide
    /// depois é o webhook (StripeWebhook) ou a reconciliação (ReconcilePayments).
    ///
    /// Proteções contra cobrança dupla, em camadas:
    /// 1. Inbox do MassTransit: a mesma mensagem não é processada duas vezes;
    /// 2. índice único em payments.OrderId: um pagamento por pedido;
    /// 3. IdempotencyKey por pedido no provedor: retry nunca gera uma segunda cobrança.
    /// </summary>
    public sealed class RequestPaymentConsumer(
        PaymentDbContext db,
        IPaymentGateway gateway,
        ILogger<RequestPaymentConsumer> logger
    ) : IConsumer<RequestPayment>
    {
        /// <summary>Igual ao número de retries do MessagingExtensions (Intervals(200, 1000, 3000)).</summary>
        private const int LastRetryAttempt = 3;

        public async Task Consume(ConsumeContext<RequestPayment> context)
        {
            var message = context.Message;
            var ct = context.CancellationToken;

            var payment = await db.Payments.FirstOrDefaultAsync(p => p.OrderId == message.OrderId, ct);
            if (payment is not null && (!payment.IsPending || payment.ProviderReference is not null))
            {
                logger.LogInformation("Pagamento do pedido {OrderId} já existe ({Status}); mensagem ignorada.",
                    message.OrderId, payment.Status);
                return;
            }

            if (payment is null)
            {
                payment = PaymentEntity.Create(message.TenantId, message.OrderId, message.Amount, message.Method, gateway.Name);
                db.Payments.Add(payment);
            }

            var result = await ChargeAsync(context, message);
            await PaymentOutcome.ApplyAsync(payment, result, context, ct);

            // um único SaveChanges: pagamento + evento (Outbox) + registro da Inbox na mesma transação
            await db.SaveChangesAsync(ct);

            logger.LogInformation("Pagamento do pedido {OrderId} via {Provider}/{Method}: {Status} {Reason}",
                message.OrderId, gateway.Name, message.Method, payment.Status, payment.FailureReason);
        }

        private async Task<GatewayResult> ChargeAsync(ConsumeContext<RequestPayment> context, RequestPayment message)
        {
            if (message.Method is not (PaymentMethods.CreditCard or PaymentMethods.Pix))
                return GatewayResult.Rejected("Forma de pagamento não suportada.");

            if (message.Method == PaymentMethods.CreditCard && string.IsNullOrWhiteSpace(message.PaymentToken))
                return GatewayResult.Rejected("Dados do cartão não informados.");

            try
            {
                return await gateway.ChargeAsync(
                    new ChargeRequest(message.OrderId, message.TenantId, message.Amount, message.Method, message.PaymentToken),
                    context.CancellationToken);
            }
            catch (PaymentProviderUnavailableException ex) when (context.GetRetryAttempt() >= LastRetryAttempt)
            {
                // nas tentativas anteriores a exceção sobe e o MassTransit tenta de novo; na última, recusamos
                // para a saga não ficar presa. Se a cobrança tiver passado mesmo assim, o webhook estorna.
                logger.LogError(ex, "Provedor indisponível após todas as tentativas; recusando o pedido {OrderId}.", message.OrderId);
                return GatewayResult.Rejected(DeclineReasons.ProviderUnavailable);
            }
        }
    }
}
