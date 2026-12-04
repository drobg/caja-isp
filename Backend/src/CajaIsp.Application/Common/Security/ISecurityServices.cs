namespace CajaIsp.Application.Common.Security;

/// <summary>Hash irreversible de contraseñas (BCrypt).</summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

/// <summary>
/// Hash determinista (HMAC-SHA256) de datos cifrados del usuario. Como el cifrado AES-GCM no es
/// determinista, este hash es lo que permite validar unicidad y buscar por correo/identificación.
/// </summary>
public interface ISensitiveDataHasher
{
    string HashEmail(string email);
    string HashIdentification(string identification);

    /// <summary>Hash para tokens de un solo uso (recuperación de contraseña).</summary>
    string HashToken(string token);
}
