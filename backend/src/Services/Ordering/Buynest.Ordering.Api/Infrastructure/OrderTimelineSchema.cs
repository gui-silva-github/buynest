using Microsoft.EntityFrameworkCore;

namespace Buynest.Ordering.Api.Infrastructure
{
    /// <summary>
    /// EnsureCreated() só cria tabelas em um banco NOVO. Bancos criados antes da linha do tempo
    /// não ganhariam a tabela "order_timeline", então ela é criada aqui de forma idempotente.
    /// Quando o projeto passar a usar EF Core Migrations, este arquivo pode ser removido.
    /// </summary>
    public static class OrderTimelineSchema
    {
        public static async Task EnsureOrderTimelineTableAsync(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();

            await db.Database.ExecuteSqlRawAsync("""
                CREATE TABLE IF NOT EXISTS order_timeline (
                    "Id" uuid NOT NULL CONSTRAINT "PK_order_timeline" PRIMARY KEY,
                    "TenantId" uuid NOT NULL,
                    "OrderId" uuid NOT NULL,
                    "Step" character varying(30) NOT NULL,
                    "Detail" character varying(500) NULL,
                    "OccurredAt" timestamp with time zone NOT NULL
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_order_timeline_OrderId_Step" ON order_timeline ("OrderId", "Step")
            """);
        }
    }
}