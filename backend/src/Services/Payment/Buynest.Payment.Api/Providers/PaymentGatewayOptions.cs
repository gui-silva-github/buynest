namespace Buynest.Payment.Api.Providers
{
    /// <summary>Configuração comum aos provedores (seção "PaymentGateway").</summary>
    public sealed class PaymentGatewayOptions
    {
        public const string Section = "PaymentGateway";
        public const string Fake = "Fake";
        public const string Stripe = "Stripe";

        /// <summary>"Fake" (simulador, padrão) ou "Stripe".</summary>
        public string Provider { get; init; } = Fake;

        /// <summary>Endereço do simulador (Fake). Ele roda dentro do próprio Payment, mas é chamado por HTTP + Polly.</summary>
        public string BaseUrl { get; init; } = "http://localhost:5005/";

        /// <summary>Depois disso um pagamento pendente (Pix não pago, 3D Secure abandonado) é cancelado.</summary>
        public int PendingTimeoutMinutes { get; init; } = 30;

        /// <summary>De quanto em quanto tempo a reconciliação consulta os pendentes no provedor.</summary>
        public int ReconcileIntervalSeconds { get; init; } = 30;

        /// <summary>Fake: o Pix "é pago" sozinho depois deste tempo.</summary>
        public int FakePixApprovalSeconds { get; init; } = 20;

        public TimeSpan PendingTimeout => TimeSpan.FromMinutes(PendingTimeoutMinutes);
        public TimeSpan ReconcileInterval => TimeSpan.FromSeconds(ReconcileIntervalSeconds);

        public bool IsStripe => string.Equals(Provider, Stripe, StringComparison.OrdinalIgnoreCase);
        public bool IsFake => string.Equals(Provider, Fake, StringComparison.OrdinalIgnoreCase);

        public IEnumerable<string> Validate()
        {
            if (!IsStripe && !IsFake)
                yield return $"PaymentGateway:Provider deve ser '{Fake}' ou '{Stripe}' (atual: '{Provider}').";
            if (IsFake && !Uri.TryCreate(BaseUrl, UriKind.Absolute, out _))
                yield return "PaymentGateway:BaseUrl deve ser uma URL absoluta.";
            if (PendingTimeoutMinutes < 1)
                yield return "PaymentGateway:PendingTimeoutMinutes deve ser maior que zero.";
            if (ReconcileIntervalSeconds < 5)
                yield return "PaymentGateway:ReconcileIntervalSeconds deve ser pelo menos 5.";
        }
    }
}
