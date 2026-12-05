namespace Buynest.Payment.Api.Providers
{
    /// <summary>
    /// Porta para o provedor de pagamento (padrão Strategy): as features só conhecem esta interface.
    /// Implementações: <see cref="Stripe.StripePaymentGateway"/> e <see cref="Fake.FakePaymentGateway"/>,
    /// escolhidas por configuração (PaymentGateway:Provider).
    /// </summary>
    public interface IPaymentGateway
    {
        /// <summary>Nome gravado na coluna Provider do pagamento ("Stripe" ou "Fake").</summary>
        string Name { get; }

        /// <summary>
        /// Cobra o pedido. Idempotente por pedido: chamar de novo com o mesmo OrderId nunca cobra duas vezes.
        /// Lança <see cref="PaymentProviderUnavailableException"/> em falha transitória (rede, 5xx, timeout).
        /// </summary>
        Task<GatewayResult> ChargeAsync(ChargeRequest request, CancellationToken ct = default);

        /// <summary>Consulta o estado atual da cobrança (usado pela reconciliação).</summary>
        Task<GatewayResult> GetStatusAsync(string providerReference, CancellationToken ct = default);

        /// <summary>
        /// Cancela uma cobrança pendente (Pix não pago, 3D Secure abandonado). Se ela foi paga no meio do caminho,
        /// devolve Approved: quem chamou decide com base no resultado real, não no que pediu.
        /// </summary>
        Task<GatewayResult> CancelAsync(string providerReference, string reason, CancellationToken ct = default);

        /// <summary>Estorna uma cobrança aprovada (compensação: o dinheiro entrou depois que o pedido já foi cancelado).</summary>
        Task RefundAsync(string providerReference, CancellationToken ct = default);

        /// <summary>O que o cliente ainda precisa fazer para concluir uma cobrança pendente (QR Code do Pix, 3D Secure).</summary>
        Task<PaymentInstructions?> GetInstructionsAsync(string providerReference, CancellationToken ct = default);
    }

    public sealed record ChargeRequest(Guid OrderId, Guid TenantId, decimal Amount, string Method, string? PaymentToken);

    public enum GatewayStatus { Approved, Rejected, Pending }

    public sealed record GatewayResult(GatewayStatus Status, string? ProviderReference, string? FailureReason = null)
    {
        public static GatewayResult Approved(string providerReference) => new(GatewayStatus.Approved, providerReference);
        public static GatewayResult Pending(string providerReference) => new(GatewayStatus.Pending, providerReference);
        public static GatewayResult Rejected(string reason, string? providerReference = null) =>
            new(GatewayStatus.Rejected, providerReference, reason);
    }

    /// <param name="ClientSecret">Cartão com 3D Secure: o front conclui com stripe.handleNextAction(clientSecret).</param>
    public sealed record PaymentInstructions(string? ClientSecret, PixInstructions? Pix);

    /// <param name="CopyPaste">Código "copia e cola" (BR Code).</param>
    public sealed record PixInstructions(string CopyPaste, string? QrCodeImageUrl, DateTime? ExpiresAt);

    /// <summary>Provedor fora do ar ou lento demais. Falha TRANSITÓRIA: vale tentar de novo.</summary>
    public sealed class PaymentProviderUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

    /// <summary>Motivos de recusa em português, sem expor detalhes sensíveis (ex.: cartão roubado vira "recusado").</summary>
    public static class DeclineReasons
    {
        public const string Generic = "Pagamento recusado.";
        public const string Expired = "Pagamento não concluído no prazo.";
        public const string ProviderUnavailable = "Provedor de pagamento indisponível. Tente novamente mais tarde.";

        public static string Translate(string? code) => code switch
        {
            "insufficient_funds" => "Saldo insuficiente.",
            "expired_card" => "Cartão expirado.",
            "incorrect_cvc" or "invalid_cvc" => "Código de segurança incorreto.",
            "incorrect_number" or "invalid_number" => "Número do cartão inválido.",
            "processing_error" => "Erro ao processar o cartão. Tente novamente.",
            "authentication_required" => "O banco exigiu autenticação e ela não foi concluída.",
            "amount_too_large" => "Valor acima do limite aprovado pelo emissor.",
            "card_declined" or "generic_decline" or "do_not_honor" or "lost_card" or "stolen_card" or "fraudulent"
                => "Cartão recusado pelo emissor.",
            _ => Generic
        };
    }
}
