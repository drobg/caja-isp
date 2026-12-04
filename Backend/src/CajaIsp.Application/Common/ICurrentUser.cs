namespace CajaIsp.Application.Common;

/// <summary>Usuario autenticado de la petición actual (se lee de los claims del JWT en la capa Api).</summary>
public interface ICurrentUser
{
    int? UserId { get; }
    string? Username { get; }
    string? Role { get; }
    int? CashId { get; }
    bool IsAuthenticated { get; }
}
