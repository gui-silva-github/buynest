using Buynest.Payment.Api.Providers.Fake;
using Buynest.Payment.Api.Providers.Stripe;
using Stripe;

namespace Buynest.Payment.Api.Providers
{
    public static class ProviderRegistration
    {
        /// <summary>
        /// Registra o IPaymentGateway escolhido em PaymentGateway:Provider. Configuração inválida
        /// derruba o serviço na subida (fail fast), com a mensagem dizendo o que corrigir.
        /// </summary>
        public static PaymentGatewayOptions AddPaymentProvider(this WebApplicationBuilder builder)
        {
            var services = builder.Services;
            var gatewaySection = builder.Configuration.GetSection(PaymentGatewayOptions.Section);
            var gateway = gatewaySection.Get<PaymentGatewayOptions>() ?? new PaymentGatewayOptions();
            ThrowIfInvalid("PaymentGateway", gateway.Validate(), "PAYMENT_PROVIDER=Fake ou Stripe", "PaymentGateway:Provider");

            services.Configure<PaymentGatewayOptions>(gatewaySection);

            var stripeSection = builder.Configuration.GetSection(StripeSettings.Section);
            services.Configure<StripeSettings>(stripeSection);

            if (gateway.IsStripe)
            {
                var stripe = stripeSection.Get<StripeSettings>() ?? new StripeSettings();
                ThrowIfInvalid("Stripe", stripe.Validate(), "STRIPE_SECRET_KEY (e opcionalmente STRIPE_PUBLISHABLE_KEY)", "Stripe:SecretKey");

                // o SDK já faz retry de falhas de rede reaproveitando a IdempotencyKey (seguro para POST)
                StripeConfiguration.MaxNetworkRetries = 2;
                services.AddSingleton(new StripeClient(stripe.SecretKey)); // thread-safe: 1 instância para a app
                services.AddScoped<IPaymentGateway, StripePaymentGateway>();
            }
            else
            {
                services.AddSingleton<FakeProviderStore>();
                services
                    .AddHttpClient<IPaymentGateway, FakePaymentGateway>(c => c.BaseAddress = new Uri(gateway.BaseUrl))
                    // Polly: retry exponencial + circuit breaker + timeout (as mesmas peças do CatalogClient do Ordering)
                    .AddStandardResilienceHandler();
            }

            return gateway;
        }

        private static void ThrowIfInvalid(string name, IEnumerable<string> errors, string dockerHint, string localKey)
        {
            var list = errors.ToList();
            if (list.Count == 0) return;

            throw new InvalidOperationException(
                $"Configuração de {name} inválida:\n - " + string.Join("\n - ", list) +
                $"\nDocker: ajuste {dockerHint} no .env." +
                $"\nLocal: dotnet user-secrets set \"{localKey}\" \"...\" no projeto Buynest.Payment.Api.");
        }
    }
}
