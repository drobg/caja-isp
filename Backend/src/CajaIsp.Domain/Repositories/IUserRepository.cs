using CajaIsp.Domain.Entities;

namespace CajaIsp.Domain.Repositories;

public interface IUserRepository
{
    /// <summary>Busca por username normalizado (mayúsculas). Incluye rol y estado.</summary>
    Task<User?> GetByUsernameAsync(string usernameNormalized, CancellationToken ct = default);
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<User?> GetByEmailHashAsync(string emailHash, CancellationToken ct = default);
    Task<User?> GetByResetTokenHashAsync(string tokenHash, CancellationToken ct = default);

    /// <summary>true si el usuario existe, está activo y tiene la sesión abierta (validación de cada request con JWT).</summary>
    Task<bool> HasActiveSessionAsync(int id, CancellationToken ct = default);

    void Add(User user);
}

public interface ICashSessionRepository
{
    /// <summary>Sesión de caja abierta por el usuario (incluye la caja), o null.</summary>
    Task<CashSession?> GetOpenByUserAsync(int userId, CancellationToken ct = default);
}
