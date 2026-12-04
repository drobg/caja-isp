using System.Security.Cryptography;
using System.Text;
using CajaIsp.Application.Common.Security;
using Microsoft.Extensions.Options;

namespace CajaIsp.Infrastructure.Security;

/// <summary>HMAC-SHA256 en hexadecimal (64 caracteres). Normaliza antes de calcular para que la búsqueda sea consistente.</summary>
public sealed class HmacSensitiveDataHasher : ISensitiveDataHasher
{
    private readonly byte[] _key;

    public HmacSensitiveDataHasher(IOptions<EncryptionOptions> options)
    {
        _key = EncryptionOptions.DecodeKey(options.Value.HmacKey, nameof(EncryptionOptions.HmacKey));
    }

    public string HashEmail(string email) => Compute("email:" + email.Trim().ToLowerInvariant());

    public string HashIdentification(string identification) => Compute("id:" + identification.Trim());

    public string HashToken(string token) => Compute("token:" + token);

    private string Compute(string value) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(value)));
}

/// <summary>BCrypt (BCrypt.Net-Next), factor de trabajo 11.</summary>
public sealed class BCryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 11;

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string passwordHash)
    {
        try { return BCrypt.Net.BCrypt.Verify(password, passwordHash); }
        catch (BCrypt.Net.SaltParseException) { return false; }
    }
}
