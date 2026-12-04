using CajaIsp.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CajaIsp.Api.Controllers;

/// <summary>Estado de la API y de la conexión a la base de datos (usado por Docker y para smoke tests).</summary>
[ApiController]
[Route("api/health")]
[AllowAnonymous]
public class HealthController(CajaIspDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var databaseUp = await db.Database.CanConnectAsync(ct);
        var body = new { status = databaseUp ? "ok" : "degradado", database = databaseUp ? "conectada" : "sin conexión", timeUtc = DateTime.UtcNow };
        return databaseUp ? Ok(body) : StatusCode(StatusCodes.Status503ServiceUnavailable, body);
    }
}
