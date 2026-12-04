using CajaIsp.Application.Menus;
using Microsoft.AspNetCore.Mvc;

namespace CajaIsp.Api.Controllers;

/// <summary>Menú de navegación del frontend, cargado desde BD según el rol del usuario.</summary>
[ApiController]
[Route("api/menu")]
[Produces("application/json")]
public class MenuController(IMenuService menus) : ControllerBase
{
    /// <summary>Opciones del menú (sidebar) para el rol del usuario autenticado.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MenuItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MenuItemResponse>>> Get(CancellationToken ct) =>
        Ok(await menus.GetForCurrentUserAsync(ct));
}
