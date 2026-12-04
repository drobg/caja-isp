using CajaIsp.Application.Auth;
using CajaIsp.Application.Cashes;
using CajaIsp.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CajaIsp.Api.Controllers;

/// <summary>
/// Cajas. ADMIN las administra; GESTOR asigna cajeros (máx. 2 por caja); el CAJERO asignado abre y
/// cierra la caja (una sola sesión abierta a la vez por caja).
/// </summary>
[ApiController]
[Route("api/cashes")]
[Produces("application/json")]
public class CashesController(ICashService cashes) : ControllerBase
{
    /// <summary>ADMIN/GESTOR: todas las cajas. CAJERO: solo las que tiene asignadas.</summary>
    [HttpGet]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Gestor},{Roles.Cajero}")]
    [ProducesResponseType<IReadOnlyList<CashResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CashResponse>>> List(CancellationToken ct) =>
        Ok(await cashes.ListAsync(ct));

    /// <summary>Detalle de la caja. 403 si un CAJERO consulta una caja que no tiene asignada.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Gestor},{Roles.Cajero}")]
    [ProducesResponseType<CashResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CashResponse>> Get(int id, CancellationToken ct) =>
        Ok(await cashes.GetAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<CashResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CashResponse>> Create(CreateCashRequest request, CancellationToken ct)
    {
        var created = await cashes.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Actualiza descripción y estado. 409 si se desactiva con sesión abierta o turnos pendientes.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<CashResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CashResponse>> Update(int id, UpdateCashRequest request, CancellationToken ct) =>
        Ok(await cashes.UpdateAsync(id, request, ct));

    /// <summary>Eliminación lógica. 409 si tiene sesión abierta o turnos pendientes.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await cashes.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Asigna un cajero activo a la caja. 409 si la caja ya tiene 2 cajeros o él ya está asignado.</summary>
    [HttpPost("{id:int}/users")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Gestor}")]
    [ProducesResponseType<CashResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CashResponse>> AssignCashier(int id, AssignCashierRequest request, CancellationToken ct) =>
        Ok(await cashes.AssignCashierAsync(id, request, ct));

    /// <summary>Desasigna un cajero. 409 si en ese momento tiene la caja abierta.</summary>
    [HttpDelete("{id:int}/users/{userId:int}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Gestor}")]
    [ProducesResponseType<CashResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CashResponse>> UnassignCashier(int id, int userId, CancellationToken ct) =>
        Ok(await cashes.UnassignCashierAsync(id, userId, ct));

    /// <summary>
    /// El cajero asignado abre la caja. 403 si no la tiene asignada; 404 si la caja no existe;
    /// 409 si otro cajero la está operando o si él ya opera otra caja.
    /// Devuelve un token nuevo con el claim cash_id: el frontend debe reemplazar el anterior.
    /// </summary>
    [HttpPost("{id:int}/open")]
    [Authorize(Roles = Roles.Cajero)]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoginResponse>> Open(int id, CancellationToken ct) =>
        Ok(await cashes.OpenAsync(id, ct));

    /// <summary>El cajero cierra su caja y la libera. Devuelve un token nuevo sin cash_id.</summary>
    [HttpPost("{id:int}/close")]
    [Authorize(Roles = Roles.Cajero)]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LoginResponse>> Close(int id, CancellationToken ct) =>
        Ok(await cashes.CloseAsync(id, ct));

    /// <summary>ADMIN/GESTOR liberan una caja que quedó abierta.</summary>
    [HttpPost("{id:int}/force-close")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Gestor}")]
    [ProducesResponseType<CashResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CashResponse>> ForceClose(int id, CancellationToken ct) =>
        Ok(await cashes.ForceCloseAsync(id, ct));
}
