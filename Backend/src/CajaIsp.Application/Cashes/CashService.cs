using CajaIsp.Application.Auth;
using CajaIsp.Application.Common;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CajaIsp.Application.Cashes;

public interface ICashService
{
    Task<IReadOnlyList<CashResponse>> ListAsync(CancellationToken ct = default);
    Task<CashResponse> GetAsync(int id, CancellationToken ct = default);
    Task<CashResponse> CreateAsync(CreateCashRequest request, CancellationToken ct = default);
    Task<CashResponse> UpdateAsync(int id, UpdateCashRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<CashResponse> AssignCashierAsync(int id, AssignCashierRequest request, CancellationToken ct = default);
    Task<CashResponse> UnassignCashierAsync(int id, int userId, CancellationToken ct = default);
    Task<LoginResponse> OpenAsync(int id, CancellationToken ct = default);
    Task<LoginResponse> CloseAsync(int id, CancellationToken ct = default);
    Task<CashResponse> ForceCloseAsync(int id, CancellationToken ct = default);
}

/// <summary>
/// Cajas: máximo 2 cajeros asignados (usercash) y una sola sesión abierta a la vez (cash_session).
/// Abrir/cerrar devuelve un token nuevo porque el claim cash_id cambia.
/// </summary>
public sealed class CashService(
    ICashRepository cashes,
    ICashSessionRepository sessions,
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IAuthService auth,
    ICurrentUser currentUser,
    IValidator<CreateCashRequest> createValidator,
    IValidator<UpdateCashRequest> updateValidator,
    IValidator<AssignCashierRequest> assignValidator,
    TimeProvider time,
    ILogger<CashService> logger) : ICashService
{
    private DateTime Now => time.GetUtcNow().UtcDateTime;
    private int CurrentUserId => currentUser.UserId ?? throw new AuthenticationFailedException("Usuario no autenticado.");

    /// <summary>ADMIN y GESTOR ven todas las cajas; el CAJERO solo las que tiene asignadas.</summary>
    public async Task<IReadOnlyList<CashResponse>> ListAsync(CancellationToken ct = default)
    {
        var list = await cashes.ListAsync(currentUser.Role == Roles.Cajero ? CurrentUserId : null, ct);
        var open = await sessions.GetOpenByCashesAsync(list.Select(c => c.Id).ToList(), ct);
        return list.Select(c => ToResponse(c, open.FirstOrDefault(s => s.CashId == c.Id))).ToList();
    }

    public async Task<CashResponse> GetAsync(int id, CancellationToken ct = default)
    {
        var cash = await GetCashAsync(id, ct);
        if (currentUser.Role == Roles.Cajero && !cash.IsAssigned(CurrentUserId)) throw NotAssigned();
        return ToResponse(cash, await sessions.GetOpenByCashAsync(id, ct));
    }

    public async Task<CashResponse> CreateAsync(CreateCashRequest request, CancellationToken ct = default)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        if (await cashes.DescriptionExistsAsync(request.Description.Trim(), null, ct))
            throw new DomainException("Ya existe una caja con esa descripción.", isConflict: true);

        var cash = Cash.Create(request.Description);
        cashes.Add(cash);
        await unitOfWork.SaveChangesAsync(ct);
        return await GetAsync(cash.Id, ct);
    }

    public async Task<CashResponse> UpdateAsync(int id, UpdateCashRequest request, CancellationToken ct = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);
        var cash = await GetCashAsync(id, ct);
        if (await cashes.DescriptionExistsAsync(request.Description.Trim(), id, ct))
            throw new DomainException("Ya existe una caja con esa descripción.", isConflict: true);
        if (cash.Active && !request.Active) await EnsureCashIsIdleAsync(cash, "desactivar", ct);

        cash.Update(request.Description, request.Active);
        await unitOfWork.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    /// <summary>Eliminación lógica de la caja y de sus asignaciones.</summary>
    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var cash = await GetCashAsync(id, ct);
        await EnsureCashIsIdleAsync(cash, "eliminar", ct);
        foreach (var assignment in cash.Assignments.Where(a => !a.IsDeleted)) assignment.SoftDelete();
        cash.SoftDelete();
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<CashResponse> AssignCashierAsync(int id, AssignCashierRequest request, CancellationToken ct = default)
    {
        await assignValidator.ValidateAndThrowAsync(request, ct);
        var cash = await GetCashAsync(id, ct);
        var user = await users.GetByIdAsync(request.UserId, ct) ?? throw new NotFoundException("Usuario", request.UserId);
        if (user.RoleId != Roles.CajeroId) throw new DomainException("Solo se pueden asignar usuarios con rol CAJERO.");
        if (user.StatusId != UserStatuses.Active) throw new DomainException("Solo se pueden asignar cajeros activos.");

        cash.AssignUser(user.Id); // máx. 2 → DomainException 409
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Cajero {Username} (Id={UserId}) asignado a la caja {Caja} (Id={CashId}) por {Gestor}",
            user.Username, user.Id, cash.Description, cash.Id, currentUser.Username);
        return await GetAsync(id, ct);
    }

    public async Task<CashResponse> UnassignCashierAsync(int id, int userId, CancellationToken ct = default)
    {
        var cash = await GetCashAsync(id, ct);
        var open = await sessions.GetOpenByCashAsync(id, ct);
        if (open?.UserId == userId)
            throw new DomainException("No se puede desasignar al cajero mientras tiene la caja abierta.", isConflict: true);

        cash.UnassignUser(userId);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Cajero Id={UserId} desasignado de la caja {Caja} (Id={CashId}) por {Gestor}",
            userId, cash.Description, cash.Id, currentUser.Username);
        return await GetAsync(id, ct);
    }

    /// <summary>El cajero asignado abre la caja. 409 si otro usuario la está operando o si él ya opera otra.</summary>
    public async Task<LoginResponse> OpenAsync(int id, CancellationToken ct = default)
    {
        var userId = CurrentUserId;
        var cash = await GetCashAsync(id, ct);
        if (!cash.IsAssigned(userId))
        {
            logger.LogWarning("El cajero {Username} intentó abrir la caja {Caja} (Id={CashId}) sin tenerla asignada",
                currentUser.Username, cash.Description, cash.Id);
            throw NotAssigned();
        }
        if (!cash.Active) throw new DomainException("La caja está inactiva.");

        var mine = await sessions.GetOpenByUserAsync(userId, ct);
        if (mine is not null)
            throw new DomainException(mine.CashId == id
                ? "Ya tiene esta caja abierta."
                : $"Ya tiene abierta la caja '{mine.Cash?.Description}'. Ciérrela antes de abrir otra.", isConflict: true);

        var current = await sessions.GetOpenByCashAsync(id, ct);
        if (current is not null)
        {
            logger.LogWarning("Intento de abrir la caja {Caja} (Id={CashId}) por {Username}: la opera {Operador}",
                cash.Description, cash.Id, currentUser.Username, current.User?.Username);
            throw new DomainException(
                $"La caja está siendo operada por {current.User?.Username}. Solo un cajero puede operarla a la vez.", isConflict: true);
        }

        // Si dos cajeros abren a la vez, el índice único filtrado de cash_session rechaza al segundo (409).
        sessions.Add(CashSession.Open(id, userId, Now));
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Caja {Caja} (Id={CashId}) abierta por {Username}", cash.Description, cash.Id, currentUser.Username);
        return await auth.IssueTokenAsync(userId, ct);
    }

    /// <summary>El cajero cierra su propia sesión de caja y recibe un token sin cash_id.</summary>
    public async Task<LoginResponse> CloseAsync(int id, CancellationToken ct = default)
    {
        var userId = CurrentUserId;
        var session = await sessions.GetOpenByUserAsync(userId, ct);
        if (session is null || session.CashId != id)
            throw new DomainException("No tiene esta caja abierta.");

        session.Close(Now);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Caja {Caja} (Id={CashId}) cerrada por {Username}", session.Cash?.Description, id, currentUser.Username);
        return await auth.IssueTokenAsync(userId, ct);
    }

    /// <summary>ADMIN/GESTOR liberan una caja que quedó abierta (p. ej. el cajero no la cerró).</summary>
    public async Task<CashResponse> ForceCloseAsync(int id, CancellationToken ct = default)
    {
        var cash = await GetCashAsync(id, ct);
        var session = await sessions.GetOpenByCashAsync(id, ct)
            ?? throw new DomainException("La caja no tiene una sesión abierta.");

        session.Close(Now);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogWarning("Cierre forzado de la caja {Caja} (Id={CashId}) operada por {Operador}, realizado por {Usuario}",
            cash.Description, cash.Id, session.User?.Username, currentUser.Username);
        return await GetAsync(id, ct);
    }

    // ---- helpers ----

    private static ForbiddenException NotAssigned() => new("No está asignado a esta caja.");

    private async Task<Cash> GetCashAsync(int id, CancellationToken ct) =>
        await cashes.GetWithAssignmentsAsync(id, ct) ?? throw new NotFoundException("Caja", id);

    private async Task EnsureCashIsIdleAsync(Cash cash, string action, CancellationToken ct)
    {
        if (await sessions.GetOpenByCashAsync(cash.Id, ct) is not null)
            throw new DomainException($"No se puede {action} la caja: está abierta por un cajero.", isConflict: true);
        if (await cashes.HasPendingTurnsAsync(cash.Id, ct))
            throw new DomainException($"No se puede {action} la caja: tiene turnos pendientes.", isConflict: true);
    }

    private static CashResponse ToResponse(Cash cash, CashSession? open) => new(
        cash.Id,
        cash.Description,
        cash.Active,
        cash.Assignments
            .Where(a => !a.IsDeleted && a.User is not null)
            .OrderBy(a => a.User!.Username)
            .Select(a => new CashUserResponse(a.UserId, a.User!.Username, a.User.Names, a.User.Lastnames))
            .ToList(),
        open is null ? null : new CashSessionResponse(open.UserId, open.User?.Username ?? string.Empty, open.OpenedAt));
}
