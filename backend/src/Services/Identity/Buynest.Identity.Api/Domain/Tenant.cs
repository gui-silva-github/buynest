using Buynest.SharedKernel.Domain;

namespace Buynest.Identity.Api.Domain
{
    /// <summary>Empresa cliente da plataforma (multi-tenant: vários clientes, mesma aplicação).</summary>
    public sealed class Tenant : Entity, IAggregateRoot
    {
        private Tenant() {}

        public string Name { get; private set; } = null!;
        public DateTime CreatedAt { get; private set; }

        public static Tenant Create(string name, Guid? id = null) => new()
        {
            Id = id ?? Guid.CreateVersion7(),
            Name = name.Trim(),
            CreatedAt = DateTime.UtcNow
        };
    }
}
