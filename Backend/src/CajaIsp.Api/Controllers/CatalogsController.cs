using CajaIsp.Application.Catalogs;
using Microsoft.AspNetCore.Mvc;

namespace CajaIsp.Api.Controllers;

/// <summary>Catálogos de solo lectura para cualquier usuario autenticado (combos del frontend).</summary>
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
