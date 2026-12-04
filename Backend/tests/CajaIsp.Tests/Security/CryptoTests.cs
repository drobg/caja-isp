using System.Security.Cryptography;
using CajaIsp.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace CajaIsp.Tests.Security;

public class CryptoTests
{
    // Claves aleatorias por ejecución: los tests no dependen de ninguna clave fija.
    private static readonly IOptions<EncryptionOptions> Options = Microsoft.Extensions.Options.Options.Create(new EncryptionOptions
    {
        Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        HmacKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
    });

    [Fact]
    public void Aes_gcm_cifra_y_descifra_con_nonce_aleatorio()
    {
        var encryptor = new AesGcmFieldEncryptor(Options);
        var c1 = encryptor.Encrypt("usuario@test.com");
        var c2 = encryptor.Encrypt("usuario@test.com");

        Assert.NotEqual("usuario@test.com", c1);
        Assert.NotEqual(c1, c2); // no determinista
        Assert.Equal("usuario@test.com", encryptor.Decrypt(c1));
        Assert.True(c1.Length <= 300); // cabe en la columna email
    }

    [Fact]
    public void Aes_gcm_detecta_manipulacion()
    {
        var encryptor = new AesGcmFieldEncryptor(Options);
        var bytes = Convert.FromBase64String(encryptor.Encrypt("0912345678"));
        bytes[^1] ^= 0xFF;
        Assert.ThrowsAny<CryptographicException>(() => encryptor.Decrypt(Convert.ToBase64String(bytes)));
    }

    [Fact]
    public void Hmac_es_determinista_y_normaliza_el_correo()
    {
        var hasher = new HmacSensitiveDataHasher(Options);
        Assert.Equal(hasher.HashEmail("User@Test.com "), hasher.HashEmail("user@test.com"));
        Assert.Equal(64, hasher.HashIdentification("0912345678").Length);
        Assert.NotEqual(hasher.HashIdentification("0912345678"), hasher.HashIdentification("0912345679"));
    }

    [Fact]
    public void Clave_invalida_falla_al_construir()
    {
        var bad = Microsoft.Extensions.Options.Options.Create(new EncryptionOptions { Key = "corta", HmacKey = "" });
        Assert.Throws<InvalidOperationException>(() => new AesGcmFieldEncryptor(bad));
    }

    [Fact]
    public void Bcrypt_verifica_contrasena()
    {
        var hasher = new BCryptPasswordHasher();
        var hash = hasher.Hash("Admin1234");
        Assert.StartsWith("$2", hash);
        Assert.True(hasher.Verify("Admin1234", hash));
        Assert.False(hasher.Verify("admin1234", hash));
        Assert.False(hasher.Verify("Admin1234", "no-es-un-hash"));
    }
}
