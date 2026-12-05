namespace Buynest.Payment.Api.Providers.Stripe
{
    /// <summary>Seção "Stripe". Segredos vêm do .env (Docker) ou de user-secrets (local), nunca do appsettings.json.</summary>
    public sealed class StripeSettings
    {
        public const string Section = "Stripe";

        /// <summary>sk_test_... (Dashboard > Developers > API keys). Só o backend conhece.</summary>
        public string SecretKey { get; init; } = string.Empty;

        /// <summary>pk_test_... Pública: o front usa no Stripe Elements / 3D Secure. Opcional.</summary>
        public string PublishableKey { get; init; } = string.Empty;

        /// <summary>whsec_... Vazio = webhook desligado (só a reconciliação decide os pendentes).</summary>
        public string WebhookSecret { get; init; } = string.Empty;

        public string Currency { get; init; } = "brl";

        /// <summary>
        /// Trava de segurança: chave sk_live_ (dinheiro de verdade) só é aceita com true.
        /// Evita que alguém rode o ambiente local com a chave de produção por engano.
        /// </summary>
        public bool AllowLiveMode { get; init; }

        public bool IsLiveMode => SecretKey.StartsWith("sk_live_", StringComparison.Ordinal)
            || SecretKey.StartsWith("rk_live_", StringComparison.Ordinal);

        public bool WebhookEnabled => !string.IsNullOrEmpty(WebhookSecret);

        public IEnumerable<string> Validate()
        {
            if (string.IsNullOrWhiteSpace(SecretKey))
                yield return "Stripe:SecretKey não configurada.";
            else if (!SecretKey.StartsWith("sk_", StringComparison.Ordinal) && !SecretKey.StartsWith("rk_", StringComparison.Ordinal))
                yield return "Stripe:SecretKey deve começar com 'sk_' (ou 'rk_' para chave restrita).";

            if (IsLiveMode && !AllowLiveMode)
                yield return "Chave de PRODUÇÃO (sk_live_) recusada: defina Stripe:AllowLiveMode = true para cobrar de verdade.";

            if (!string.IsNullOrEmpty(PublishableKey))
            {
                if (!PublishableKey.StartsWith("pk_", StringComparison.Ordinal))
                    yield return "Stripe:PublishableKey deve começar com 'pk_'.";
                else if (PublishableKey.StartsWith("pk_live_", StringComparison.Ordinal) != IsLiveMode)
                    yield return "Stripe:PublishableKey e Stripe:SecretKey são de modos diferentes (teste x produção).";
            }

            if (WebhookEnabled && !WebhookSecret.StartsWith("whsec_", StringComparison.Ordinal))
                yield return "Stripe:WebhookSecret deve começar com 'whsec_'.";

            if (Currency.Length != 3)
                yield return "Stripe:Currency deve ter 3 letras (ex.: brl).";
        }
    }
}
