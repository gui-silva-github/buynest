using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Serialization;

namespace Buynest.Ordering.Api.Infrastructure
{
    /// <summary>Comunicação SÍNCRONA (HTTP) com o Catalog: preço/status vêm da fonte da verdade, nunca do front.</summary>
    public interface ICatalogClient
    {
        Task<CatalogProduct?> GetProductAsync(Guid productId, CancellationToken ct = default);
    }

    public record CatalogProduct(Guid Id, string Sku, string Name, decimal Price, [property: JsonConverter(typeof(JsonStringEnumConverter))] CatalogProductStatus Status);

    public enum CatalogProductStatus { Active = 1, Inactive = 2, Blocked = 3 }

    public sealed class CatalogClient(HttpClient http) : ICatalogClient
    {
        public async Task<CatalogProduct?> GetProductAsync(Guid productId, CancellationToken ct = default)
        {
            using var response = await http.GetAsync($"api/products/{productId}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<CatalogProduct>(ct);
        }
    }

    /// <summary>Repassa o JWT do usuário para a chamada ao Catalog (mesmo tenant, mesmas permissões).</summary>
    public sealed class ForwardAuthorizationHandler(IHttpContextAccessor accessor) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var header = accessor.HttpContext?.Request.Headers.Authorization.ToString();
            if (!string.IsNullOrEmpty(header) && AuthenticationHeaderValue.TryParse(header, out var value))
                request.Headers.Authorization = value;
            
            return base.SendAsync(request, cancellationToken);
        }
    }
}