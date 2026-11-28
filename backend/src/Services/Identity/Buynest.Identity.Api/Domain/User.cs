using Buynest.SharedKernel.Domain;

namespace Buynest.Identity.Api.Domain
{
    public sealed class User : Entity, IAggregateRoot, ITenantEntity
    {
        private User() {}

        public Guid TenantId { get; private set; }
        public string Name { get; private set; } = null!;
        public string Email { get; private set; } = null!;
        public string PasswordHash { get; private set; } = null!;
        public string Role { get; private set; } = null!;
        public bool IsActive { get; private set; }
        public DateTime CreatedAt { get; private set; }

        // Factory Method: única forma de criar um usuário válido
        public static User Create(Guid tenantId, string name, string email, string role) => new()
        {
            TenantId = tenantId,
            Name = name.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        public void SetPasswordHash(string hash) => PasswordHash = hash;
    }
}
