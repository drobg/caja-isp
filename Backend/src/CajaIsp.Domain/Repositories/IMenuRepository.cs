using CajaIsp.Domain.Entities;

namespace CajaIsp.Domain.Repositories;

public interface IMenuRepository
{
    /// <summary>Opciones de menú asignadas al rol (tabla rol_menu), ordenadas por <c>order</c>.</summary>
    Task<IReadOnlyList<Menu>> GetByRoleAsync(string roleName, CancellationToken ct = default);
}
