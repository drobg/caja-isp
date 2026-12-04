using System.Security.Claims;
using CajaIsp.Application.Common;

namespace CajaIsp.Api.Infrastructure;

/// <summary>Lee el usuario autenticado de los claims del JWT (sub, username, role, cash_id).</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public int? UserId => ParseInt(Find("sub") ?? Find(ClaimTypes.NameIdentifier));
    public string? Username => Find("username") ?? Find(ClaimTypes.Name);
    public string? Role => Find("role") ?? Find(ClaimTypes.Role);
    public int? CashId => ParseInt(Find("cash_id"));

    private string? Find(string type) => IsAuthenticated ? Principal!.FindFirst(type)?.Value : null;

    private static int? ParseInt(string? value) => int.TryParse(value, out var n) ? n : null;
}
