namespace CajaIsp.Infrastructure.Security;

/// <summary>
/// Claves de cifrado leídas de configuración (sección "Encryption" o variables de entorno
/// <c>Encryption__Key</c> / <c>Encryption__HmacKey</c>). Nunca se definen en el código.
/// Ambas deben ser 32 bytes aleatorios codificados en base64 y distintas entre sí.
/// </summary>
public sealed class EncryptionOptions
{
    public const string SectionName = "Encryption";

    /// <summary>Clave AES-256-GCM para cifrar correo e identificación de usuarios.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Clave HMAC-SHA256 para los hashes de búsqueda/unicidad.</summary>
    public string HmacKey { get; set; } = string.Empty;

    internal static byte[] DecodeKey(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"Falta la clave de cifrado '{SectionName}:{name}' en la configuración.");
        byte[] bytes;
        try { bytes = Convert.FromBase64String(value); }
        catch (FormatException) { throw new InvalidOperationException($"La clave '{SectionName}:{name}' no es base64 válido."); }
        if (bytes.Length != 32)
            throw new InvalidOperationException($"La clave '{SectionName}:{name}' debe tener 32 bytes (256 bits); tiene {bytes.Length}.");
        return bytes;
    }
}
