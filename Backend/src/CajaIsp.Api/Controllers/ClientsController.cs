using System.Text;
using CajaIsp.Application.Clients;
using CajaIsp.Application.Common;
using CajaIsp.Application.Common.Import;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CajaIsp.Api.Controllers;

/// <summary>
/// Mantenimiento de clientes (solo CAJERO). Un cliente se registra una sola vez: la identificación es única
/// y se busca por ella antes de registrarlo.
/// </summary>
[ApiController]
[Route("api/clients")]
[Produces("application/json")]
[Authorize(Roles = Roles.Cajero)]
public class ClientsController(IClientService clients, IClientBulkService bulk) : ControllerBase
{
    /// <summary>Lista paginada. <c>search</c>: identificación, nombres, apellidos o correo (parcial).</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<ClientResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ClientResponse>>> Search([FromQuery] ClientQuery query, CancellationToken ct) =>
        Ok(await clients.SearchAsync(query, ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType<ClientResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClientResponse>> Get(int id, CancellationToken ct) =>
        Ok(await clients.GetAsync(id, ct));

    /// <summary>Búsqueda exacta por identificación. 404 si el cliente no está registrado.</summary>
    [HttpGet("by-identification/{identification}")]
    [ProducesResponseType<ClientResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClientResponse>> GetByIdentification(string identification, CancellationToken ct) =>
        Ok(await clients.GetByIdentificationAsync(identification, ct));

    /// <summary>Registra un cliente. 409 si la identificación ya existe.</summary>
    [HttpPost]
    [ProducesResponseType<ClientResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClientResponse>> Create(CreateClientRequest request, CancellationToken ct)
    {
        var created = await clients.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Actualiza datos de contacto (la identificación no se modifica).</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType<ClientResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClientResponse>> Update(int id, UpdateClientRequest request, CancellationToken ct) =>
        Ok(await clients.UpdateAsync(id, request, ct));

    /// <summary>Activa o desactiva. 409 si se desactiva con contratos vigentes.</summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<ClientResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClientResponse>> ChangeStatus(int id, ChangeClientStatusRequest request, CancellationToken ct) =>
        Ok(await clients.ChangeStatusAsync(id, request, ct));

    /// <summary>Eliminación lógica. 409 si tiene contratos vigentes.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await clients.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>
    /// Carga masiva desde .xlsx o .csv. Columnas: names, lastnames, identification, email, phonenumber, address,
    /// referenceaddress. Máx. 500 filas y 5 MB. Responde 200 con el resumen aunque haya filas con errores.
    /// </summary>
    [HttpPost("bulk")]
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
    [Produces("text/csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Template()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(bulk.GetCsvTemplate())).ToArray();
        return File(bytes, "text/csv", "plantilla_clientes.csv");
    }
}
