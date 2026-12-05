using Buynest.Contracts;
using Buynest.Payment.Api.Providers;
using MassTransit;
using PaymentEntity = Buynest.Payment.Api.Domain.Payment;

namespace Buynest.Payment.Api.Features
{
    /// <summary>
    /// Única regra repetida entre as fatias (consumer, webhook e reconciliação): aplicar a decisão do provedor
    /// ao pagamento e avisar a saga. O evento vai para a Outbox e só sai quando o SaveChanges confirmar a
    /// mudança no banco: "mudar o estado" e "publicar o evento" acontecem juntos ou não acontecem.
    /// </summary>
    public static class PaymentOutcome
    {
        /// <returns>true se o pagamento saiu de Pending (houve decisão).</returns>
        public static async Task<bool> ApplyAsync(PaymentEntity payment, GatewayResult result, IPublishEndpoint publish, CancellationToken ct)
        {
            if (!payment.IsPending) return false; // quem chegou primeiro (webhook ou reconciliação) já decidiu

            switch (result.Status)
            {
                case GatewayStatus.Approved:
                    payment.Approve(result.ProviderReference!);
                    await publish.Publish(new PaymentApproved(payment.OrderId, payment.Id), ct);
                    return true;

                case GatewayStatus.Rejected:
                    var reason = result.FailureReason ?? DeclineReasons.Generic;
                    payment.Reject(reason, result.ProviderReference ?? payment.ProviderReference);
                    await publish.Publish(new PaymentRejected(payment.OrderId, payment.Id, reason), ct);
                    return true;

                default: // Pending: guarda a referência e espera o webhook / a reconciliação
                    if (result.ProviderReference is not null && result.ProviderReference != payment.ProviderReference)
                        payment.SetProviderReference(result.ProviderReference);
                    return false;
            }
        }
    }
}
