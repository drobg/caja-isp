using CajaIsp.Application.Common;
using CajaIsp.Application.Contracts;
using CajaIsp.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CajaIsp.Api.Controllers;

/// <summary>
/// Procesos de caja sobre contratos (CAJERO con caja abierta; 409 si no la tiene): contratar servicio, pagos,
/// cambio de servicio, cambio de forma de pago y cancelación. ADMIN y GESTOR solo consultan.
/// </summary>
[ApiController]
[Route("api/contracts")]
[Produces("application/json")]
[Authorize(Roles = $"{Roles.Admin},{Roles.Gestor},{Roles.Cajero}")]
public class ContractsController(IContractService contracts) : ControllerBase
{
    /// <summary>Lista paginada. Filtros: clientId, identification (exacta) y status (VIG, SUS, REN, CAN).</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<ContractResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ContractResponse>>> Search([FromQuery] ContractQuery query, CancellationToken ct) =>
        Ok(await contracts.SearchAsync(query, ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType<ContractResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContractResponse>> Get(int id, CancellationToken ct) =>
        Ok(await contracts.GetAsync(id, ct));

    /// <summary>
    /// Contratar servicio: <c>clientId</c> (cliente existente) o <c>client</c> (datos personales del cliente nuevo),
    /// más servicio, forma de pago y duración en meses (1–36, por defecto 12).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = Roles.Cajero)]
    [ProducesResponseType<ContractResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContractResponse>> Create(CreateContractRequest request, CancellationToken ct)
    {
        var created = await contracts.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Cambio de servicio: el contrato pasa a SUS y se devuelve el nuevo contrato REN (misma fecha fin).</summary>
    [HttpPost("{id:int}/change-service")]
    [Authorize(Roles = Roles.Cajero)]
    [ProducesResponseType<ContractResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContractResponse>> ChangeService(int id, ChangeServiceRequest request, CancellationToken ct) =>
        Ok(await contracts.ChangeServiceAsync(id, request, ct));

    [HttpPost("{id:int}/change-payment-method")]
    [Authorize(Roles = Roles.Cajero)]
    [ProducesResponseType<ContractResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContractResponse>> ChangePaymentMethod(int id, ChangePaymentMethodRequest request, CancellationToken ct) =>
        Ok(await contracts.ChangePaymentMethodAsync(id, request, ct));

    /// <summary>Cancelación: estado CAN y fecha fin = ahora.</summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = Roles.Cajero)]
    [ProducesResponseType<ContractResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContractResponse>> Cancel(int id, CancellationToken ct) =>
        Ok(await contracts.CancelAsync(id, ct));

    [HttpGet("{id:int}/payments")]
    [ProducesResponseType<IReadOnlyList<PaymentResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PaymentResponse>>> Payments(int id, CancellationToken ct) =>
        Ok(await contracts.GetPaymentsAsync(id, ct));

    /// <summary>Registra un pago del contrato vigente. Sin <c>amount</c> se cobra el precio del servicio.</summary>
    [HttpPost("{id:int}/payments")]
    [Authorize(Roles = Roles.Cajero)]
    [ProducesResponseType<PaymentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PaymentResponse>> RegisterPayment(int id, RegisterPaymentRequest request, CancellationToken ct)
    {
        var payment = await contracts.RegisterPaymentAsync(id, request, ct);
        return CreatedAtAction(nameof(Payments), new { id }, payment);
    }
}
