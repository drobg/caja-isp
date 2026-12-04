using CajaIsp.Application.Catalogs;
using CajaIsp.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CajaIsp.Api.Controllers;

/// <summary>Catálogos para cualquier usuario autenticado (combos del frontend). Los servicios los mantiene el ADMIN.</summary>
[ApiController]
[Route("api/catalogs")]
[Produces("application/json")]
public class CatalogsController(ICatalogService catalogs) : ControllerBase
{
    /// <summary>Servicios de internet con velocidad, precio y equipos incluidos.</summary>
    [HttpGet("services")]
    [ProducesResponseType<IReadOnlyList<ServiceResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ServiceResponse>>> Services(CancellationToken ct) =>
        Ok(await catalogs.GetServicesAsync(ct));

    [HttpGet("services/{id:int}")]
    [ProducesResponseType<ServiceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceResponse>> Service(int id, CancellationToken ct) =>
        Ok(await catalogs.GetServiceAsync(id, ct));

    /// <summary>Crea un servicio con sus equipos (solo ADMIN). 409 si el nombre ya existe.</summary>
    [HttpPost("services")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<ServiceResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ServiceResponse>> CreateService(SaveServiceRequest request, CancellationToken ct)
    {
        var created = await catalogs.CreateServiceAsync(request, ct);
        return CreatedAtAction(nameof(Service), new { id = created.Id }, created);
    }

    /// <summary>Actualiza el servicio y reemplaza su lista de equipos (solo ADMIN).</summary>
    [HttpPut("services/{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<ServiceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ServiceResponse>> UpdateService(int id, SaveServiceRequest request, CancellationToken ct) =>
        Ok(await catalogs.UpdateServiceAsync(id, request, ct));

    /// <summary>Eliminación lógica del servicio y sus equipos (solo ADMIN). 409 si hay contratos vigentes que lo usan.</summary>
    [HttpDelete("services/{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteService(int id, CancellationToken ct)
    {
        await catalogs.DeleteServiceAsync(id, ct);
        return NoContent();
    }

    [HttpGet("payment-methods")]
    [ProducesResponseType<IReadOnlyList<CatalogItemResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CatalogItemResponse>>> PaymentMethods(CancellationToken ct) =>
        Ok(await catalogs.GetPaymentMethodsAsync(ct));

    /// <summary>Tipos de atención: su id es el prefijo del código de turno (AC, PS, CS, CF, CC).</summary>
    [HttpGet("attention-types")]
    [ProducesResponseType<IReadOnlyList<CatalogItemResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CatalogItemResponse>>> AttentionTypes(CancellationToken ct) =>
        Ok(await catalogs.GetAttentionTypesAsync(ct));

    [HttpGet("contract-statuses")]
    [ProducesResponseType<IReadOnlyList<CatalogItemResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CatalogItemResponse>>> ContractStatuses(CancellationToken ct) =>
        Ok(await catalogs.GetContractStatusesAsync(ct));
}
