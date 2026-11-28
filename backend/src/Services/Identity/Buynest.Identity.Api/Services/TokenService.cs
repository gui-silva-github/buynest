using System.Text;
using Buynest.BuildingBlocks.Auth;
using Buynest.Identity.Api.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Buynest.Identity.Api.Services
{
    public interface ITokenService
    {
        TokenResult CreateToken(User user, string tenantName);
    }

    public record TokenResult(string AccessToken, DateTime ExpiresAt);

    public sealed class TokenService(IOptions<JwtOptions> options) : ITokenService
    {
        private readonly JwtOptions _jwt = options.Value;

        public TokenResult CreateToken(User user, string tenantName)
        {
            var expiresAt = DateTime.UtcNow.AddMinutes(_jwt.ExpirationMinutes);

            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = _jwt.Issuer,
                Audience = _jwt.Audience,
                Expires = expiresAt,
                Claims = new Dictionary<string, object>
                {
                    [BuynestClaims.Subject] = user.Id.ToString(),
                    [BuynestClaims.Name] = user.Name,
                    [BuynestClaims.Email] = user.Email,
                    [BuynestClaims.Role] = user.Role,
                    [BuynestClaims.TenantId] = user.TenantId.ToString(),
                    ["tenant_name"] = tenantName
                },
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
                    SecurityAlgorithms.HmacSha256
                )
            };

            return new TokenResult(new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
        }
    }
}
