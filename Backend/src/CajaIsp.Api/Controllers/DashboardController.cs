using CajaIsp.Application.Dashboard;
using CajaIsp.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CajaIsp.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Produces("application/json")]
public class DashboardController(IDashboardService dashboard) : ControllerBase
{
    /// <summary>
    /// Bienvenida (todos los roles): datos del usuario y turnos atendidos hoy según el rol
    /// (<c>fn_turns_attended_today</c>). ADMIN/GESTOR reciben además los usuarios pendientes de aprobación.
    /// </summary>
    [HttpGet("welcome")]
    [ProducesResponseType<WelcomeResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WelcomeResponse>> Welcome(CancellationToken ct) =>
        Ok(await dashboard.GetWelcomeAsync(ct));

    /// <summary>
    /// Indicadores del ADMIN (<c>sp_dashboard_indicators</c>): usuarios, cajas, cajeros y gestores. Fechas locales
    /// inclusivas (yyyy-MM-dd); sin fechas = hoy. Rango máximo 366 días.
    /// </summary>
    [HttpGet("indicators")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<DashboardIndicatorsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DashboardIndicatorsResponse>> Indicators([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct) =>
        Ok(await dashboard.GetIndicatorsAsync(from, to, ct));
}
