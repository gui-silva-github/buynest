using Buynest.Payment.Api.Domain;
using Buynest.Payment.Api.Persistence;
using Buynest.Payment.Api.Providers;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PaymentEntity = Buynest.Payment.Api.Domain.Payment;

namespace Buynest.Payment.Api.Features.ReconcilePayments
{
    /// <summary>
    /// FATIA "reconciliar pendentes" (BackgroundService): de tempos em tempos pergunta ao provedor como estão
    /// os pagamentos pendentes. Cobre o que o webhook não cobre:
    /// - webhook desligado (modo Fake ou Stripe sem whsec_) ou perdido (serviço fora do ar quando o Stripe chamou);
    /// - prazo: pendente há mais de PendingTimeoutMinutes é cancelado no provedor e recusado aqui,
    ///   o que faz a saga devolver o estoque reservado e cancelar o pedido.
    ///
    /// Com várias instâncias do Payment rodando, duas podem pegar o mesmo pagamento: a concorrência otimista
    /// (xmin) deixa só uma gravar; a outra recebe DbUpdateConcurrencyException e segue em frente.
    /// </summary>
    public sealed class PendingPaymentsReconciler(
        IServiceScopeFactory scopes,
        IOptions<PaymentGatewayOptions> options,
        ILogger<PendingPaymentsReconciler> logger
    ) : BackgroundService
    {
        private const int BatchSize = 50;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(options.Value.ReconcileInterval);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await ReconcileOnceAsync(stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    // nunca derruba o serviço: tenta de novo no próximo ciclo
                    logger.LogError(ex, "Falha na reconciliação de pagamentos pendentes.");
                }
            }
        }

        public async Task ReconcileOnceAsync(CancellationToken ct)
        {
            List<Guid> pendingIds;
            using (var scope = scopes.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
                pendingIds = await db.Payments.AsNoTracking()
                    .Where(p => p.Status == PaymentStatus.Pending)
                    .OrderBy(p => p.CreatedAt)
                    .Select(p => p.Id)
                    .Take(BatchSize)
                    .ToListAsync(ct);
            }

            // um escopo (DbContext + Outbox) por pagamento: a falha de um não atrapalha os outros
            foreach (var id in pendingIds)
                await ReconcileAsync(id, ct);
        }

        private async Task ReconcileAsync(Guid paymentId, CancellationToken ct)
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
            var gateway = scope.ServiceProvider.GetRequiredService<IPaymentGateway>();
            var publish = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

            var payment = await db.Payments.FirstOrDefaultAsync(p => p.Id == paymentId, ct);
            if (payment is null || !payment.IsPending) return;

            try
            {
                var result = await DecideAsync(payment, gateway, ct);
                if (result is null) return;

                if (await PaymentOutcome.ApplyAsync(payment, result, publish, ct))
                {
                    await db.SaveChangesAsync(ct);
                    logger.LogInformation("Reconciliação: pagamento {PaymentId} do pedido {OrderId} agora {Status} {Reason}",
                        payment.Id, payment.OrderId, payment.Status, payment.FailureReason);
                }
            }
            catch (PaymentProviderUnavailableException ex)
            {
                logger.LogWarning("Reconciliação do pagamento {PaymentId} adiada: {Message}", paymentId, ex.Message);
            }
            catch (DbUpdateConcurrencyException)
            {
                logger.LogInformation("Pagamento {PaymentId} foi decidido por outro processo (webhook) durante a reconciliação.", paymentId);
            }
        }

        private async Task<GatewayResult?> DecideAsync(PaymentEntity payment, IPaymentGateway gateway, CancellationToken ct)
        {
            var expired = payment.IsExpired(options.Value.PendingTimeout, DateTime.UtcNow);

            if (payment.ProviderReference is null)
                // ainda sem referência: o consumer está no meio da cobrança (ou em retry). Só intervém se passou do prazo.
                return expired ? GatewayResult.Rejected(DeclineReasons.Expired) : null;

            if (expired)
            {
                // cancela no provedor ANTES de recusar aqui: se o cliente pagou no último segundo, o resultado vem Approved
                var canceled = await gateway.CancelAsync(payment.ProviderReference, DeclineReasons.Expired, ct);
                return canceled.Status == GatewayStatus.Pending
                    ? GatewayResult.Rejected(DeclineReasons.Expired, payment.ProviderReference)
                    : canceled;
            }

            var current = await gateway.GetStatusAsync(payment.ProviderReference, ct);
            return current.Status == GatewayStatus.Pending ? null : current;
        }
    }
}
