using CajaIsp.Application.Common;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;

namespace CajaIsp.Application.Cashes;

/// <summary>
/// Las operaciones de caja (atender turnos, contratos, pagos) exigen que el cajero tenga una caja abierta.
/// Se comprueba en BD, no solo con el claim cash_id, por si la caja se cerró de forma forzada.
/// </summary>
public interface ICashierGuard
{
    /// <summary>Sesión de caja abierta del cajero actual; 409 si no tiene ninguna.</summary>
    Task<CashSession> RequireOpenCashAsync(CancellationToken ct = default);
}

public sealed class CashierGuard(ICashSessionRepository sessions, ICurrentUser currentUser) : ICashierGuard
{
    public async Task<CashSession> RequireOpenCashAsync(CancellationToken ct = default)
    {
        var userId = currentUser.UserId ?? throw new AuthenticationFailedException("Usuario no autenticado.");
        return await sessions.GetOpenByUserAsync(userId, ct)
            ?? throw new DomainException("Debe abrir una caja para realizar esta operación.", isConflict: true);
    }
}
