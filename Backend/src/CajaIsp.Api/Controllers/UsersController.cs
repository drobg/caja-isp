using System.Text;
using CajaIsp.Application.Common;
using CajaIsp.Application.Common.Import;
using CajaIsp.Application.Users;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CajaIsp.Api.Controllers;

/// <summary>
/// Usuarios GESTOR y CAJERO. ADMIN los crea activos; GESTOR los crea pendientes (PEN) y un ADMIN los aprueba.
/// Editar, cambiar estado, aprobar, eliminar y la carga masiva son exclusivos del ADMIN.
/// </summary>
[ApiController]
[Route("api/users")]
[Produces("application/json")]
[Authorize(Roles = $"{Roles.Admin},{Roles.Gestor}")]
public class UsersController(IUserService users, IUserBulkService bulk) : ControllerBase
{
    /// <summary>Lista paginada. <c>search</c>: username, nombres o apellidos (parcial); correo o identificación (exacto).</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<UserResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<UserResponse>>> Search([FromQuery] UserQuery query, CancellationToken ct) =>
        Ok(await users.SearchAsync(query, ct));

    /// <summary>Pendientes de aprobación: ADMIN ve todos; GESTOR los que él creó (pantalla de bienvenida).</summary>
    [HttpGet("pending")]
    [ProducesResponseType<IReadOnlyList<UserResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserResponse>>> Pending(CancellationToken ct) =>
        Ok(await users.GetPendingAsync(ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> Get(int id, CancellationToken ct) =>
        Ok(await users.GetAsync(id, ct));

    /// <summary>Crea un GESTOR o CAJERO. 409 si el username, correo o identificación ya existen.</summary>
    [HttpPost]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Create(CreateUserRequest request, CancellationToken ct)
    {
        var created = await users.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Actualiza nombres, apellidos, correo, identificación y rol (solo ADMIN).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Update(int id, UpdateUserRequest request, CancellationToken ct) =>
        Ok(await users.UpdateAsync(id, request, ct));

    /// <summary>Cambia el estado a ACT, INA o BLO (solo ADMIN). Al desactivar/bloquear se libera su caja.</summary>
    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> ChangeStatus(int id, ChangeUserStatusRequest request, CancellationToken ct) =>
        Ok(await users.ChangeStatusAsync(id, request, ct));

    /// <summary>Aprueba un usuario pendiente creado por un GESTOR (solo ADMIN).</summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> Approve(int id, CancellationToken ct) =>
        Ok(await users.ApproveAsync(id, ct));

    /// <summary>Eliminación lógica (solo ADMIN). Libera su sesión de caja y sus asignaciones.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await users.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>
    /// Carga masiva de GESTOR/CAJERO desde .xlsx o .csv (solo ADMIN). Columnas:
    /// username, password, names, lastnames, email, identification, role. Máx. 500 filas y 5 MB.
    /// Responde 200 con el resumen aunque haya filas con errores.
    /// </summary>
    [HttpPost("bulk")]
    [Authorize(Roles = Roles.Admin)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(BulkImportLimits.MaxFileBytes + 64 * 1024)]
    [ProducesResponseType<BulkImportResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BulkImportResult>> Bulk([FromForm] BulkUploadRequest request, CancellationToken ct)
    {
        var file = request.File;
        if (file is null || file.Length == 0) throw new DomainException("Debe adjuntar un archivo .xlsx o .csv.");
        if (file.Length > BulkImportLimits.MaxFileBytes) throw new DomainException("El archivo supera el máximo de 5 MB.");

        await using var stream = file.OpenReadStream();
        return Ok(await bulk.ImportAsync(stream, file.FileName, ct));
    }

    /// <summary>Plantilla CSV con las columnas esperadas para la carga masiva.</summary>
    [HttpGet("bulk/template")]
    [Authorize(Roles = Roles.Admin)]
    [Produces("text/csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Template()
    {
        // BOM UTF-8 para que Excel muestre bien las tildes.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(bulk.GetCsvTemplate())).ToArray();
        return File(bytes, "text/csv", "plantilla_usuarios.csv");
    }
}

/// <summary>
/// Formulario multipart de la carga masiva (campo <c>file</c>). Swashbuckle exige envolver el IFormFile
/// en una clase con [FromForm]; un parámetro IFormFile suelto con [FromForm] rompe la generación de swagger.json.
/// </summary>
public sealed class BulkUploadRequest
{
    /// <summary>Archivo .xlsx o .csv.</summary>
    public IFormFile? File { get; set; }
}
