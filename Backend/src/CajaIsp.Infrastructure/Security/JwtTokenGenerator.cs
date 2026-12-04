using System.Security.Claims;
using CajaIsp.Application.Auth;
using CajaIsp.Domain.Entities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;

namespace CajaIsp.Infrastructure.Security;

/// <summary>
/// Emite un JWE: el JWT se firma (HS512) y luego se cifra (A256KW + A256CBC-HS512), así las claims
/// (sub, username, role, cash_id) no son legibles por el cliente ni por terceros.
/// </summary>
public sealed class JwtTokenGenerator(IOptions<JwtOptions> options, TimeProvider time) : IJwtTokenGenerator
{
    private readonly JsonWebTokenHandler _handler = new();

    public (string Token, DateTime ExpiresAt) Generate(User user, string roleName, int? cashId)
    {
        var o = options.Value;
        var now = time.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(o.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtClaimNames.Subject, user.Id.ToString()),
            new(JwtClaimNames.Username, user.Username),
            new(JwtClaimNames.Role, roleName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
        };
        if (cashId is not null) claims.Add(new Claim(JwtClaimNames.CashId, cashId.Value.ToString()));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = o.Issuer,
            Audience = o.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(o.GetSigningKey(), SecurityAlgorithms.HmacSha512),
            EncryptingCredentials = new EncryptingCredentials(
                o.GetEncryptionKey(), SecurityAlgorithms.Aes256KW, SecurityAlgorithms.Aes256CbcHmacSha512),
        };

        return (_handler.CreateToken(descriptor), expires);
    }
}
