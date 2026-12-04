using CajaIsp.Domain.Entities;

namespace CajaIsp.Domain.Repositories;

public interface ICashRepository
{
    /// <summary>
    /// Caja con sus asignaciones, INCLUIDAS las desasignadas (eliminación lógica), para que
    /// <see cref="Cash.AssignUser"/> pueda restaurar una asignación previa. Incluye el usuario de cada asignación.
    /// </summary>
    Task<Cash?> GetWithAssignmentsAsync(int id, CancellationToken ct = default);

    /// <summary>Cajas no eliminadas con asignaciones vigentes y sus usuarios.</summary>
    Task<IReadOnlyList<Cash>> ListAsync(int? assignedUserId = null, CancellationToken ct = default);

    Task<bool> DescriptionExistsAsync(string description, int? excludeId = null, CancellationToken ct = default);

    /// <summary>true si la caja tiene turnos pendientes o llamados (no se puede eliminar ni desactivar).</summary>
    Task<bool> HasPendingTurnsAsync(int cashId, CancellationToken ct = default);

    /// <summary>Asignaciones vigentes del usuario (para liberarlas al eliminarlo).</summary>
    Task<IReadOnlyList<UserCash>> GetAssignmentsByUserAsync(int userId, CancellationToken ct = default);

    void Add(Cash cash);
}
