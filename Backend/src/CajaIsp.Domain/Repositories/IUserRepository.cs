using CajaIsp.Domain.Entities;

namespace CajaIsp.Domain.Repositories;

/// <summary>Filtro de búsqueda de usuarios. Correo/identificación están cifrados: se buscan por hash exacto.</summary>
public sealed record UserFilter(
    int Skip,
    int Take,
    string? Text = null,
    string? EmailHash = null,
    string? IdentificationHash = null,
    string? StatusId = null,
    int? RoleId = null,
    IReadOnlyCollection<int>? AllowedRoleIds = null,
    int? CreatedBy = null);

public interface IUserRepository
{
    /// <summary>Busca por username normalizado (mayúsculas). Incluye rol y estado.</summary>
    Task<User?> GetByUsernameAsync(string usernameNormalized, CancellationToken ct = default);
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<User?> GetByEmailHashAsync(string emailHash, CancellationToken ct = default);
    Task<User?> GetByResetTokenHashAsync(string tokenHash, CancellationToken ct = default);

    /// <summary>true si el usuario existe, está activo y tiene la sesión abierta (validación de cada request con JWT).</summary>
    Task<bool> HasActiveSessionAsync(int id, CancellationToken ct = default);

    Task<(IReadOnlyList<User> Items, int Total)> SearchAsync(UserFilter filter, CancellationToken ct = default);

    Task<bool> UsernameExistsAsync(string usernameNormalized, CancellationToken ct = default);
    Task<bool> EmailHashExistsAsync(string emailHash, int? excludeUserId = null, CancellationToken ct = default);
    Task<bool> IdentificationHashExistsAsync(string identificationHash, int? excludeUserId = null, CancellationToken ct = default);

    /// <summary>Para la carga masiva: cuáles de estos valores ya existen (usuarios no eliminados).</summary>
    Task<ExistingUserKeys> GetExistingKeysAsync(
        IReadOnlyCollection<string> usernamesNormalized,
        IReadOnlyCollection<string> emailHashes,
        IReadOnlyCollection<string> identificationHashes,
        CancellationToken ct = default);

    /// <summary>Usernames por id (para mostrar quién creó/aprobó).</summary>
    Task<IReadOnlyDictionary<int, string>> GetUsernamesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    void Add(User user);
}

public sealed record ExistingUserKeys(
    IReadOnlySet<string> UsernamesNormalized,
    IReadOnlySet<string> EmailHashes,
    IReadOnlySet<string> IdentificationHashes);

public interface ICashSessionRepository
{
    /// <summary>Sesión de caja abierta por el usuario (incluye la caja), o null.</summary>
    Task<CashSession?> GetOpenByUserAsync(int userId, CancellationToken ct = default);

    /// <summary>Sesión abierta en la caja (incluye el usuario que la opera), o null.</summary>
    Task<CashSession?> GetOpenByCashAsync(int cashId, CancellationToken ct = default);

    /// <summary>Sesiones abiertas de varias cajas (incluye usuario), para listados.</summary>
    Task<IReadOnlyList<CashSession>> GetOpenByCashesAsync(IReadOnlyCollection<int> cashIds, CancellationToken ct = default);

    void Add(CashSession session);
}
