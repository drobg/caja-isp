using Microsoft.IdentityModel.Tokens;

namespace CajaIsp.Infrastructure.Security;

/// <summary>
/// Configuración del JWT (sección "Jwt" o variables <c>Jwt__*</c>). Las claves nunca van en el código.
/// El token se firma con HMAC-SHA512 y sus claims se cifran (JWE: A256KW + A256CBC-HS512).
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Clave de firma HMAC-SHA512, base64 de al menos 64 bytes.</summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Clave de cifrado de claims (A256KW), base64 de exactamente 32 bytes.</summary>
    public string EncryptionKey { get; set; } = string.Empty;

    public string Issuer { get; set; } = "CajaIsp.Api";
    public string Audience { get; set; } = "CajaIsp.Frontend";
    public int ExpirationMinutes { get; set; } = 60;

    public bool IsValid(out string error)
    {
        error = string.Empty;
        if (!TryDecode(SigningKey, out var signing) || signing.Length < 64)
            error = "Jwt:SigningKey es obligatoria: base64 de al menos 64 bytes.";
        else if (!TryDecode(EncryptionKey, out var encryption) || encryption.Length != 32)
            error = "Jwt:EncryptionKey es obligatoria: base64 de exactamente 32 bytes.";
        else if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
            error = "Jwt:Issuer y Jwt:Audience son obligatorios.";
        else if (ExpirationMinutes is < 1 or > 1440)
            error = "Jwt:ExpirationMinutes debe estar entre 1 y 1440.";
        return error.Length == 0;
    }

    public SymmetricSecurityKey GetSigningKey() => new(Convert.FromBase64String(SigningKey));
    public SymmetricSecurityKey GetEncryptionKey() => new(Convert.FromBase64String(EncryptionKey));

    /// <summary>Parámetros de validación compartidos por la API (JwtBearer) y los tests.</summary>
    public TokenValidationParameters CreateValidationParameters() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = GetSigningKey(),
        TokenDecryptionKey = GetEncryptionKey(),
        RequireSignedTokens = true,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha512, SecurityAlgorithms.Aes256KW, SecurityAlgorithms.Aes256CbcHmacSha512],
        NameClaimType = JwtClaimNames.Username,
        RoleClaimType = JwtClaimNames.Role,
    };

    private static bool TryDecode(string? value, out byte[] bytes)
    {
        bytes = [];
        if (string.IsNullOrWhiteSpace(value)) return false;
        try { bytes = Convert.FromBase64String(value); return true; }
        catch (FormatException) { return false; }
    }
}

/// <summary>Nombres de los claims propios del token.</summary>
public static class JwtClaimNames
{
    public const string Subject = "sub";
    public const string Username = "username";
    public const string Role = "role";
    public const string CashId = "cash_id";
}
