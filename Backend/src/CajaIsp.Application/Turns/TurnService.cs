using CajaIsp.Application.Cashes;
using CajaIsp.Application.Common;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CajaIsp.Application.Turns;

public interface ITurnService
{
    Task<PagedResult<TurnResponse>> SearchAsync(TurnQuery query, CancellationToken ct = default);
    Task<TurnResponse> GetAsync(int id, CancellationToken ct = default);
    Task<TurnResponse> CreateAsync(CreateTurnRequest request, CancellationToken ct = default);
    Task<TurnResponse> ReassignAsync(int id, ReassignTurnRequest request, CancellationToken ct = default);
    Task<TurnResponse> CancelAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<TurnResponse>> GetQueueAsync(CancellationToken ct = default);
    Task<TurnResponse> CallAsync(int id, CancellationToken ct = default);
    Task<TurnResponse> AttendAsync(int id, AttendTurnRequest request, CancellationToken ct = default);
}

/// <summary>
/// Turnos: el GESTOR los crea y asigna a cajas (código por <c>sp_generate_turn_code</c>); el CAJERO, con su caja
/// abierta, llama y atiende los turnos de esa caja y registra la atención (<c>attention</c>) del cliente.
/// </summary>
public sealed class TurnService(
    ITurnRepository turns,
    ICashRepository cashes,
    IClientRepository clients,
    ICatalogRepository catalogs,
    IUserRepository users,
    IUnitOfWork unitOfWork,
    ICashierGuard cashierGuard,
    ICurrentUser currentUser,
    IValidator<CreateTurnRequest> createValidator,
    IValidator<ReassignTurnRequest> reassignValidator,
    IValidator<AttendTurnRequest> attendValidator,
    TimeProvider time,
    ILogger<TurnService> logger) : ITurnService
{
    private DateTime Now => time.GetUtcNow().UtcDateTime;
    private int CurrentUserId => currentUser.UserId ?? throw new AuthenticationFailedException("Usuario no autenticado.");

    public async Task<PagedResult<TurnResponse>> SearchAsync(TurnQuery query, CancellationToken ct = default)
    {
        var page = new PageQuery(query.Page, query.PageSize);
        var (from, to) = BusinessCalendar.DayRangeUtc(query.Date ?? BusinessCalendar.Today(time));
        var filter = new TurnFilter(page.Skip, page.SafePageSize, from, to, query.CashId,
            Normalize(query.Status), Normalize(query.AttentionType), null);
        var (items, total) = await turns.SearchAsync(filter, ct);
        return new PagedResult<TurnResponse>(await ToResponsesAsync(items, ct), total, page.SafePage, page.SafePageSize);
    }

    public async Task<TurnResponse> GetAsync(int id, CancellationToken ct = default) =>
        await ToResponseAsync(await GetTurnAsync(id, ct), ct);

    public async Task<TurnResponse> CreateAsync(CreateTurnRequest request, CancellationToken ct = default)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        var attentionType = request.AttentionTypeId.Trim().ToUpperInvariant();
        if (!await catalogs.AttentionTypeExistsAsync(attentionType, ct)) throw new NotFoundException("Tipo de atención", attentionType);
        var cash = await GetOperableCashAsync(request.CashId, ct);

        // El SP incrementa la secuencia en su propia transacción; si luego falla el guardado queda un número sin usar,
        // lo cual es aceptable (los turnos no necesitan numeración sin huecos).
        var code = await turns.GenerateCodeAsync(attentionType, ct);
        var turn = Turn.Create(code, attentionType, cash.Id, CurrentUserId, Now);
        turns.Add(turn);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Turno {Codigo} creado para la caja {Caja} por {Gestor}", code, cash.Description, currentUser.Username);
        return await GetAsync(turn.Id, ct);
    }

    public async Task<TurnResponse> ReassignAsync(int id, ReassignTurnRequest request, CancellationToken ct = default)
    {
        await reassignValidator.ValidateAndThrowAsync(request, ct);
        var turn = await GetTurnAsync(id, ct);
        if (turn.CashId == request.CashId) throw new DomainException("El turno ya está asignado a esa caja.");
        var cash = await GetOperableCashAsync(request.CashId, ct);

        var previous = turn.Cash?.Description;
        turn.Reassign(cash.Id);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Turno {Codigo} reasignado de {CajaAnterior} a {CajaNueva} por {Gestor}",
            turn.Description, previous, cash.Description, currentUser.Username);
        return await GetAsync(id, ct);
    }

    /// <summary>Anula un turno no atendido. GESTOR: cualquiera; CAJERO: solo los de su caja abierta.</summary>
    public async Task<TurnResponse> CancelAsync(int id, CancellationToken ct = default)
    {
        var turn = await GetTurnAsync(id, ct);
        if (currentUser.Role == Roles.Cajero) await EnsureOwnCashAsync(turn, ct);

        turn.Cancel();
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Turno {Codigo} anulado por {Usuario}", turn.Description, currentUser.Username);
        return await GetAsync(id, ct);
    }

    /// <summary>Cola de la caja abierta del cajero (pendientes y llamados, por orden de llegada).</summary>
    public async Task<IReadOnlyList<TurnResponse>> GetQueueAsync(CancellationToken ct = default)
    {
        var session = await cashierGuard.RequireOpenCashAsync(ct);
        return await ToResponsesAsync(await turns.GetQueueAsync(session.CashId, ct), ct);
    }

    /// <summary>Llama un turno pendiente. Solo un turno llamado a la vez por caja.</summary>
    public async Task<TurnResponse> CallAsync(int id, CancellationToken ct = default)
    {
        var turn = await GetTurnAsync(id, ct);
        var session = await EnsureOwnCashAsync(turn, ct);

        var called = (await turns.GetQueueAsync(session.CashId, ct)).FirstOrDefault(t => t.Status == TurnStatuses.Called && t.Id != id);
        if (called is not null)
            throw new DomainException($"Ya tiene el turno {called.Description} en atención. Atiéndalo o anúlelo antes de llamar otro.", isConflict: true);

        turn.Call();
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Turno {Codigo} llamado en la caja {CashId} por {Cajero}", turn.Description, session.CashId, currentUser.Username);
        return await GetAsync(id, ct);
    }

    /// <summary>Marca el turno como atendido y registra la atención del cliente.</summary>
    public async Task<TurnResponse> AttendAsync(int id, AttendTurnRequest request, CancellationToken ct = default)
    {
        await attendValidator.ValidateAndThrowAsync(request, ct);
        var turn = await GetTurnAsync(id, ct);
        var session = await EnsureOwnCashAsync(turn, ct);
        var client = await clients.GetByIdAsync(request.ClientId, ct) ?? throw new NotFoundException("Cliente", request.ClientId);

        turn.MarkAttended(CurrentUserId, Now);
        var attention = Attention.Start(turn, client.Id);
        attention.Complete();
        turns.AddAttention(attention);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Turno {Codigo} atendido en la caja {CashId} por {Cajero}: cliente {Identificacion}",
            turn.Description, session.CashId, currentUser.Username, client.Identification);
        return await GetAsync(id, ct);
    }

    // ---- helpers ----

    private async Task<Turn> GetTurnAsync(int id, CancellationToken ct) =>
        await turns.GetByIdAsync(id, ct) ?? throw new NotFoundException("Turno", id);

    /// <summary>La caja destino de un turno debe existir, estar activa y tener al menos un cajero asignado.</summary>
    private async Task<Cash> GetOperableCashAsync(int cashId, CancellationToken ct)
    {
        var cash = await cashes.GetWithAssignmentsAsync(cashId, ct) ?? throw new NotFoundException("Caja", cashId);
        if (!cash.Active) throw new DomainException("La caja está inactiva.", isConflict: true);
        if (!cash.Assignments.Any(a => !a.IsDeleted))
            throw new DomainException("La caja no tiene cajeros asignados.", isConflict: true);
        return cash;
    }

    /// <summary>El cajero solo opera turnos de la caja que tiene abierta.</summary>
    private async Task<CashSession> EnsureOwnCashAsync(Turn turn, CancellationToken ct)
    {
        var session = await cashierGuard.RequireOpenCashAsync(ct);
        if (turn.CashId != session.CashId)
        {
            logger.LogWarning("El cajero {Cajero} intentó operar el turno {Codigo} de otra caja (caja del turno {TurnCash}, caja abierta {OpenCash})",
                currentUser.Username, turn.Description, turn.CashId, session.CashId);
            throw new ForbiddenException("El turno pertenece a otra caja.");
        }
        return session;
    }

    private static string? Normalize(string? code) => string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant();

    private async Task<TurnResponse> ToResponseAsync(Turn turn, CancellationToken ct) =>
        (await ToResponsesAsync([turn], ct))[0];

    private async Task<IReadOnlyList<TurnResponse>> ToResponsesAsync(IReadOnlyList<Turn> items, CancellationToken ct)
    {
        var ids = items.Select(t => t.GestorUserId)
            .Concat(items.Where(t => t.AttendedBy is not null).Select(t => t.AttendedBy!.Value))
            .Distinct().ToList();
        var usernames = ids.Count == 0 ? new Dictionary<int, string>() : await users.GetUsernamesAsync(ids, ct);
        return items.Select(t => t.ToResponse(usernames)).ToList();
    }
}
