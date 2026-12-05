using Buynest.BuildingBlocks;
using Buynest.BuildingBlocks.Messaging;
using Buynest.BuildingBlocks.Persistence;
using Buynest.Payment.Api.Features.Checkout;
using Buynest.Payment.Api.Features.ListPayments;
using Buynest.Payment.Api.Features.ProcessPayment;
using Buynest.Payment.Api.Features.ReconcilePayments;
using Buynest.Payment.Api.Features.StripeWebhook;
using Buynest.Payment.Api.Persistence;
using Buynest.Payment.Api.Providers;
using Buynest.Payment.Api.Providers.Fake;
using Buynest.Payment.Api.Providers.Stripe;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults("Payment");

builder.Services.AddDbContext<PaymentDbContext>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

// Fake (simulador) ou Stripe, conforme PaymentGateway:Provider
var gateway = builder.AddPaymentProvider();

builder.Services.AddHostedService<PendingPaymentsReconciler>();

builder.Services.AddMessaging<PaymentDbContext>(builder.Configuration, "payment", bus =>
{
    bus.AddConsumer<RequestPaymentConsumer>();
});

var app = builder.Build();

var stripe = app.Services.GetRequiredService<IOptions<StripeSettings>>().Value;
if (gateway.IsStripe)
    app.Logger.LogInformation("Pagamentos via Stripe em modo {Mode}; webhook {Webhook}; pendentes expiram em {Timeout} min.",
        stripe.IsLiveMode ? "LIVE (cobranças reais!)" : "TESTE",
        stripe.WebhookEnabled ? "ligado" : "DESLIGADO (só reconciliação)",
        gateway.PendingTimeoutMinutes);
else
    app.Logger.LogInformation("Pagamentos via simulador (Fake) em {BaseUrl}; Pix aprovado após {Seconds}s; pendentes expiram em {Timeout} min.",
        gateway.BaseUrl, gateway.FakePixApprovalSeconds, gateway.PendingTimeoutMinutes);

app.UseServiceDefaults();
app.MapStripeWebhook();
app.MapCheckout();
app.MapListPayments();
if (gateway.IsFake)
    app.MapFakeProvider();

await app.EnsureDatabaseAsync<PaymentDbContext>();

app.Run();
