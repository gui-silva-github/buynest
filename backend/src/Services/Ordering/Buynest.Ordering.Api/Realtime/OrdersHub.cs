using System.Text.RegularExpressions;
using Buynest.BuildingBlocks.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Buynest.Ordering.Api.Realtime
{
    /// <summary>
    /// WebSocket (SignalR): o servidor EMPURRA mudanças de status para o front (padrão Observer).
    /// Cada conexão entra no grupo do seu tenant.
    /// </summary>
    [Authorize]
    public sealed class OrdersHub : Hub
    {
        public static string TenantGroup(Guid tenantId) => $"tenant:{tenantId}";

        public override async Task OnConnectedAsync()
        {
            var tenant = Context.User?.FindFirst(BuynestClaims.TenantId)?.Value;
            if (Guid.TryParse(tenant, out var tenantId))
                await Groups.AddToGroupAsync(Context.ConnectionId, TenantGroup(tenantId));
            
            await base.OnConnectedAsync();
        }
    }

    public interface IOrderNotifier
    {
        Task NotifyAsync(Guid tenantId, Guid orderId, string number, string status, string? reason);
        Task NotifyTimelineAsync(Guid tenantId, Guid orderId, string step, string? detail, DateTime occurredAt);
    }

    public sealed class SignalROrderNotifier(IHubContext<OrdersHub> hub) : IOrderNotifier
    {
        public Task NotifyAsync(Guid tenantId, Guid orderId, string number, string status, string? reason) =>
            hub.Clients.Group(OrdersHub.TenantGroup(tenantId))
                .SendAsync("OrderStatusChanged", new { orderId, number, status, reason });
        
        public Task NotifyTimelineAsync(Guid tenantId, Guid orderId, string step, string? detail, DateTime occurredAt) => 
            hub.Clients.Group(OrdersHub.TenantGroup(tenantId))
                .SendAsync("OrderTimelineUpdated", new { orderId, step, detail, occurredAt });
    }
}