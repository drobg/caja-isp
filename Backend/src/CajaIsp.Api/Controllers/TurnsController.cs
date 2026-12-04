using CajaIsp.Application.Common;
using CajaIsp.Application.Turns;
using CajaIsp.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CajaIsp.Api.Controllers;

/// <summary>
/// Turnos. El GESTOR los crea y asigna a cajas (código XX9999 generado por <c>sp_generate_turn_code</c>);
/// el CAJERO, con su caja abierta, llama y atiende los turnos de esa caja.
/// </summary>
[ApiController]
[Route("api/turns")]
[Produces("application/json")]
public class TurnsController(ITurnService turns) : ControllerBase
{
    /// <summary>Turnos de un día (por defecto hoy, hora de Ecuador). Filtros: cashId, status (PEN, LLA, ATE, ANU), attentionType.</summary>
    [HttpGet]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Gestor}")]
    [ProducesResponseType<PagedResult<TurnResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TurnResponse>>> Search([FromQuery] TurnQuery query, CancellationToken ct) =>
        Ok(await turns.SearchAsync(query, ct));

    [HttpGet("{id:int}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Gestor},{Roles.Cajero}")]
    [ProducesResponseType<TurnResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TurnResponse>> Get(int id, CancellationToken ct) =>
        Ok(await turns.GetAsync(id, ct));

    /// <summary>Crea un turno para una caja activa con cajeros asignados.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Gestor)]
    [ProducesResponseType<TurnResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TurnResponse>> Create(CreateTurnRequest request, CancellationToken ct)
    {
        var created = await turns.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Reasigna un turno pendiente a otra caja.</summary>
    [HttpPatch("{id:int}/cash")]
    [Authorize(Roles = Roles.Gestor)]
    [ProducesResponseType<TurnResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TurnResponse>> Reassign(int id, ReassignTurnRequest request, CancellationToken ct) =>
        Ok(await turns.ReassignAsync(id, request, ct));

    /// <summary>Anula un turno no atendido. El CAJERO solo los de su caja abierta.</summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = $"{Roles.Gestor},{Roles.Cajero}")]
    [ProducesResponseType<TurnResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TurnResponse>> Cancel(int id, CancellationToken ct) =>
        Ok(await turns.CancelAsync(id, ct));

    /// <summary>Cola de la caja abierta del cajero: turnos pendientes y llamados por orden de llegada.</summary>
    [HttpGet("queue")]
    [Authorize(Roles = Roles.Cajero)]
    [ProducesResponseType<IReadOnlyList<TurnResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<TurnResponse>>> Queue(CancellationToken ct) =>
        Ok(await turns.GetQueueAsync(ct));

    /// <summary>Llama un turno pendiente de su caja. 409 si ya tiene otro turno llamado.</summary>
    [HttpPost("{id:int}/call")]
    [Authorize(Roles = Roles.Cajero)]
    [ProducesResponseType<TurnResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TurnResponse>> Call(int id, CancellationToken ct) =>
        Ok(await turns.CallAsync(id, ct));

    /// <summary>Marca el turno como atendido y registra la atención del cliente.</summary>
    [HttpPost("{id:int}/attend")]
    [Authorize(Roles = Roles.Cajero)]
    [ProducesResponseType<TurnResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TurnResponse>> Attend(int id, AttendTurnRequest request, CancellationToken ct) =>
        Ok(await turns.AttendAsync(id, request, ct));
}
