using Microsoft.AspNetCore.HttpOverrides;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Ocelot.Provider.Polly;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile($"ocelot.{builder.Environment.EnvironmentName}.json", optional: false, reloadOnChange: true);

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()
));

// O front chega pelo nginx (Docker) ou pelo proxy do Vite (dev): o IP real vem no X-Forwarded-For.
// ForwardLimit = 1 usa só o último IP, adicionado pelo proxy, e ignora valores forjados pelo cliente.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
    o.ForwardLimit = 1;
    o.KnownNetworks.Clear(); // .NET 10: KnownIPNetworks
    o.KnownProxies.Clear();
});

builder.Services.AddOcelot(builder.Configuration).AddPolly();

var app = builder.Build();

app.UseForwardedHeaders();

// O rate limit do Ocelot identifica o cliente por um header (ClientIdHeader no ocelot.*.json).
// O gateway preenche esse header com o IP do cliente, sempre sobrescrevendo, para que não dê para burlar o limite.
// Sem isso, todos os clientes caem no mesmo "balde" e dividem o mesmo limite de requisições.
const string RateLimitClientHeader = "Oc-Client";
app.Use((context, next) =>
{
    context.Request.Headers[RateLimitClientHeader] = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    return next(context);
});

app.UseCors();
app.UseWebSockets();
await app.UseOcelot();

app.Run();

