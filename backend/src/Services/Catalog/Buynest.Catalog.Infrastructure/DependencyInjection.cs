using Buynest.BuildingBlocks.Messaging;
using Buynest.Catalog.Application.Abstractions;
using Buynest.Catalog.Domain.Products;
using Buynest.Catalog.Infrastructure.Caching;
using Buynest.Catalog.Infrastructure.Messaging;
using Buynest.Catalog.Infrastructure.Persistence;
using Buynest.Catalog.Infrastructure.Persistence.Repositories;
using Buynest.Catalog.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Buynest.Catalog.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<CatalogDbContext>(o => o.UseNpgsql(configuration.GetConnectionString("Database")));

            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<IProductQueries, ProductQueries>();
            services.AddScoped<IIntegrationEventPublisher, MassTransitEventPublisher>();
            // sem estado próprio (só usa o IDistributedCache, que já é singleton): 1 instância basta
            services.AddSingleton<IProductListCache, DistributedProductListCache>();

            // Redis se configurado; senão cache em memória (útil para rodar sem Docker)
            var redis = configuration.GetConnectionString("Redis");
            if (string.IsNullOrWhiteSpace(redis))
                services.AddDistributedMemoryCache();
            else
                services.AddStackExchangeRedisCache(o =>
                {
                    o.Configuration = redis;
                    o.InstanceName = "buynest:"; // prefixo das chaves: o Redis pode ser compartilhado
                });

            // MassTransit + RabbitMQ + Outbox no CatalogDbContext (sem isso o IPublishEndpoint não existe)
            services.AddMessaging<CatalogDbContext>(configuration, "catalog");

            return services;
        }
    }
}
