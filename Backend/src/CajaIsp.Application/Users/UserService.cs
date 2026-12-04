using CajaIsp.Application.Common;
using CajaIsp.Application.Common.Security;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using CajaIsp.Domain.Rules;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CajaIsp.Application.Users;

public interface IUserService
{
    Task<PagedResult<UserResponse>> SearchAsync(UserQuery query, CancellationToken ct = default);
    Task<UserResponse> GetAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<UserResponse>> GetPendingAsync(CancellationToken ct = default);
    Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<UserResponse> UpdateAsync(int id, UpdateUserRequest request, CancellationToken ct = default);
    Task<UserResponse> ChangeStatusAsync(int id, ChangeUserStatusRequest request, CancellationToken ct = default);
    Task<UserResponse> ApproveAsync(int id, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

/// <summary>
/// Gestión de usuarios internos. Solo se administran GESTOR y CAJERO: los ADMIN no se listan,
/// editan ni eliminan desde la API (sus datos se consultan con /api/auth/me).
/// </summary>
public sealed class UserService(
    IUserRepository users,
    ICashRepository cashes,
    ICashSessionRepository cashSessions,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ISensitiveDataHasher dataHasher,
    ICurrentUser currentUser,
    IValidator<CreateUserRequest> createValidator,
    IValidator<UpdateUserRequest> updateValidator,
    IValidator<ChangeUserStatusRequest> statusValidator,
    TimeProvider time,
    ILogger<UserService> logger) : IUserService
{
    internal static readonly int[] ManagedRoleIds = [Roles.GestorId, Roles.CajeroId];

    private DateTime Now => time.GetUtcNow().UtcDateTime;
    private int CurrentUserId => currentUser.UserId ?? throw new AuthenticationFailedException("Usuario no autenticado.");

    public async Task<PagedResult<UserResponse>> SearchAsync(UserQuery query, CancellationToken ct = default)
    {
        var page = new PageQuery(query.Page, query.PageSize, query.Search);
        var filter = BuildFilter(page.Search, page.Skip, page.SafePageSize) with
        {
            StatusId = NormalizeCode(query.Status),
            RoleId = RoleIdOrNull(query.Role),
        };
        var (items, total) = await users.SearchAsync(filter, ct);
        return new PagedResult<UserResponse>(await ToResponsesAsync(items, ct), total, page.SafePage, page.SafePageSize);
    }

    public async Task<UserResponse> GetAsync(int id, CancellationToken ct = default) =>
        (await ToResponsesAsync([await GetManagedAsync(id, ct)], ct))[0];

    /// <summary>Pendientes de aprobación: el ADMIN ve todos; el GESTOR solo los que él creó.</summary>
    public async Task<IReadOnlyList<UserResponse>> GetPendingAsync(CancellationToken ct = default)
    {
        var filter = new UserFilter(0, 100, StatusId: UserStatuses.Pending, AllowedRoleIds: ManagedRoleIds,
            CreatedBy: currentUser.Role == Roles.Gestor ? CurrentUserId : null);
        var (items, _) = await users.SearchAsync(filter, ct);
        return await ToResponsesAsync(items, ct);
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);

        var emailHash = dataHasher.HashEmail(request.Email);
        var identificationHash = dataHasher.HashIdentification(request.Identification);
        await EnsureUniqueAsync(DomainRules.NormalizeUsername(request.Username), emailHash, identificationHash, null, ct);

        var user = User.Create(
            request.Username, request.Names, request.Lastnames,
            request.Email, emailHash, request.Identification, identificationHash,
            passwordHasher.Hash(request.Password), RoleId(request.Role),
            currentUser.Role, CurrentUserId, Now);
        users.Add(user);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Usuario {Username} (Id={UserId}, rol {Rol}) creado por {Creador} en estado {Estado}",
            user.Username, user.Id, request.Role.ToUpperInvariant(), currentUser.Username, user.StatusId);
        return await GetAsync(user.Id, ct);
    }

    public async Task<UserResponse> UpdateAsync(int id, UpdateUserRequest request, CancellationToken ct = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);
        var user = await GetManagedAsync(id, ct);

        var emailHash = dataHasher.HashEmail(request.Email);
        var identificationHash = dataHasher.HashIdentification(request.Identification);
        await EnsureUniqueAsync(null, emailHash, identificationHash, id, ct);

        var newRoleId = RoleId(request.Role);
        if (user.RoleId == Roles.CajeroId && newRoleId != Roles.CajeroId)
            await EnsureCashierIsFreeAsync(user, "cambiar su rol", ct);

        user.UpdateProfile(request.Names, request.Lastnames, request.Email, emailHash,
            request.Identification, identificationHash, newRoleId);
        await unitOfWork.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<UserResponse> ChangeStatusAsync(int id, ChangeUserStatusRequest request, CancellationToken ct = default)
    {
        await statusValidator.ValidateAndThrowAsync(request, ct);
        var user = await GetManagedAsync(id, ct);
        var previous = user.StatusId;
        var status = request.Status.Trim().ToUpperInvariant();

        user.ChangeStatus(status);
        if (status != UserStatuses.Active) await CloseOpenCashSessionAsync(user, ct);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Estado del usuario {Username} (Id={UserId}) cambiado de {Anterior} a {Nuevo} por {Admin}",
            user.Username, user.Id, previous, status, currentUser.Username);
        return await GetAsync(id, ct);
    }

    public async Task<UserResponse> ApproveAsync(int id, CancellationToken ct = default)
    {
        var user = await GetManagedAsync(id, ct);
        user.Approve(CurrentUserId, Now);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Usuario {Username} (Id={UserId}) aprobado por {Admin}", user.Username, user.Id, currentUser.Username);
        return await GetAsync(id, ct);
    }

    /// <summary>Eliminación lógica: libera su sesión de caja y sus asignaciones a cajas.</summary>
    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var user = await GetManagedAsync(id, ct);
        await CloseOpenCashSessionAsync(user, ct);
        foreach (var assignment in await cashes.GetAssignmentsByUserAsync(user.Id, ct))
            assignment.SoftDelete();
        user.SoftDelete();
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---- helpers ----

    /// <summary>
    /// Usuario GESTOR/CAJERO no eliminado. Los ADMIN quedan fuera (404): ningún ADMIN puede editarse,
    /// cambiar de estado ni eliminarse desde la API, lo que también evita que el admin se bloquee a sí mismo.
    /// </summary>
    private async Task<User> GetManagedAsync(int id, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(id, ct);
        if (user is null || !ManagedRoleIds.Contains(user.RoleId)) throw new NotFoundException("Usuario", id);
        return user;
    }

    private UserFilter BuildFilter(string? search, int skip, int take)
    {
        var text = search?.Trim();
        if (string.IsNullOrEmpty(text)) return new UserFilter(skip, take, AllowedRoleIds: ManagedRoleIds);
        // Correo e identificación están cifrados: solo admiten búsqueda exacta por hash.
        if (text.Contains('@')) return new UserFilter(skip, take, EmailHash: dataHasher.HashEmail(text), AllowedRoleIds: ManagedRoleIds);
        if (DomainRules.IsValidIdentification(text))
            return new UserFilter(skip, take, IdentificationHash: dataHasher.HashIdentification(text), AllowedRoleIds: ManagedRoleIds);
        return new UserFilter(skip, take, Text: text, AllowedRoleIds: ManagedRoleIds);
    }

    private async Task EnsureUniqueAsync(string? usernameNormalized, string emailHash, string identificationHash, int? excludeId, CancellationToken ct)
    {
        if (usernameNormalized is not null && await users.UsernameExistsAsync(usernameNormalized, ct))
            throw new DomainException(DomainRules.Messages.UsernameDuplicated, isConflict: true);
        if (await users.EmailHashExistsAsync(emailHash, excludeId, ct))
            throw new DomainException("El correo electrónico ya está registrado en otro usuario.", isConflict: true);
        if (await users.IdentificationHashExistsAsync(identificationHash, excludeId, ct))
            throw new DomainException("La identificación ya está registrada en otro usuario.", isConflict: true);
    }

    private async Task EnsureCashierIsFreeAsync(User user, string action, CancellationToken ct)
    {
        if (await cashSessions.GetOpenByUserAsync(user.Id, ct) is not null)
            throw new DomainException($"No se puede {action}: el cajero tiene una caja abierta.", isConflict: true);
        if ((await cashes.GetAssignmentsByUserAsync(user.Id, ct)).Count > 0)
            throw new DomainException($"No se puede {action}: el cajero está asignado a una o más cajas. Desasígnelo primero.", isConflict: true);
    }

    private async Task CloseOpenCashSessionAsync(User user, CancellationToken ct)
    {
        var session = await cashSessions.GetOpenByUserAsync(user.Id, ct);
        if (session is null) return;
        session.Close(Now);
        logger.LogWarning("Sesión de caja {CashId} del usuario {Username} cerrada automáticamente al desactivarlo/eliminarlo",
            session.CashId, user.Username);
    }

    private async Task<IReadOnlyList<UserResponse>> ToResponsesAsync(IReadOnlyList<User> items, CancellationToken ct)
    {
        var ids = items.SelectMany(u => new[] { u.CreatedBy, u.ApprovedBy }).OfType<int>().Distinct().ToList();
        var names = ids.Count == 0 ? new Dictionary<int, string>() : await users.GetUsernamesAsync(ids, ct);
        string? NameOf(int? id) => id is not null && names.TryGetValue(id.Value, out var n) ? n : null;

        return items.Select(u => new UserResponse(
            u.Id, u.Username, u.Names, u.Lastnames, u.Email, u.Identification,
            u.Role?.Name ?? RoleName(u.RoleId), u.StatusId, u.Status?.Description ?? u.StatusId,
            u.IsSessionActive, u.FailedAttempts, u.LastLogin, u.CreatedAt,
            u.CreatedBy, NameOf(u.CreatedBy), u.ApprovedBy, NameOf(u.ApprovedBy), u.ApprovedAt)).ToList();
    }

    internal static int RoleId(string role) => role.Trim().ToUpperInvariant() switch
    {
        Roles.Gestor => Roles.GestorId,
        Roles.Cajero => Roles.CajeroId,
        _ => throw new DomainException("El rol debe ser GESTOR o CAJERO."),
    };

    private static int? RoleIdOrNull(string? role) => string.IsNullOrWhiteSpace(role) ? null : RoleId(role);

    private static string RoleName(int roleId) => roleId switch
    {
        Roles.AdminId => Roles.Admin,
        Roles.GestorId => Roles.Gestor,
        Roles.CajeroId => Roles.Cajero,
        _ => Roles.Cliente,
    };

    private static string? NormalizeCode(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
}
