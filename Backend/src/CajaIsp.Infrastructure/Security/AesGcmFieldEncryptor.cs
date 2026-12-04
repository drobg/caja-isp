using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace CajaIsp.Infrastructure.Security;

/// <summary>Cifrado reversible de campos sensibles (correo e identificación del usuario).</summary>
public interface IFieldEncryptor
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
}

/// <summary>
/// AES-256-GCM. Formato almacenado: base64( nonce[12] | tag[16] | ciphertext ).
/// Nonce aleatorio por valor: el mismo dato cifrado dos veces produce textos distintos
/// (por eso la búsqueda/unicidad usa el hash HMAC).
/// </summary>
public sealed class AesGcmFieldEncryptor : IFieldEncryptor
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private readonly byte[] _key;

    public AesGcmFieldEncryptor(IOptions<EncryptionOptions> options)
    {
        _key = EncryptionOptions.DecodeKey(options.Value.Key, nameof(EncryptionOptions.Key));
    }

    public string Encrypt(string plainText)
    {
        var plain = Encoding.UTF8.GetBytes(plainText);
        var buffer = new byte[NonceSize + TagSize + plain.Length];
        var nonce = buffer.AsSpan(0, NonceSize);
        var tag = buffer.AsSpan(NonceSize, TagSize);
        var cipher = buffer.AsSpan(NonceSize + TagSize);

        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(nonce, plain, cipher, tag);
        return Convert.ToBase64String(buffer);
    }

    public string Decrypt(string cipherText)
    {
        var buffer = Convert.FromBase64String(cipherText);
        if (buffer.Length < NonceSize + TagSize)
            throw new CryptographicException("Valor cifrado con formato inválido.");

        var nonce = buffer.AsSpan(0, NonceSize);
        var tag = buffer.AsSpan(NonceSize, TagSize);
        var cipher = buffer.AsSpan(NonceSize + TagSize);
        var plain = new byte[cipher.Length];

        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(nonce, cipher, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }
}
