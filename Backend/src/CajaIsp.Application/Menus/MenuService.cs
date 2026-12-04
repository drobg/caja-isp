using CajaIsp.Application.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;

namespace CajaIsp.Application.Menus;

/// <summary>Opción del sidebar. <c>Children</c> permite submenús (parent_id).</summary>
public record MenuItemResponse(int Id, string Label, string? Icon, string? Route, int Order, IReadOnlyList<MenuItemResponse> Children);

public interface IMenuService
{
    Task<IReadOnlyList<MenuItemResponse>> GetForCurrentUserAsync(CancellationToken ct = default);
}

/// <summary>Menú según el rol del usuario autenticado (claim role del JWT), leído de menu + rol_menu.</summary>
public sealed class MenuService(IMenuRepository menus, ICurrentUser currentUser) : IMenuService
{
    public async Task<IReadOnlyList<MenuItemResponse>> GetForCurrentUserAsync(CancellationToken ct = default)
    {
        var role = currentUser.Role ?? throw new AuthenticationFailedException("No se pudo determinar el rol del usuario.");
        var items = await menus.GetByRoleAsync(role, ct);
        return BuildTree(items);
    }

    /// <summary>
    /// Arma el árbol: raíces = sin padre o cuyo padre no está asignado al rol (así un submenú
    /// asignado sin su padre sigue siendo visible). Respeta el orden de la consulta.
    /// </summary>
    public static IReadOnlyList<MenuItemResponse> BuildTree(IReadOnlyList<Menu> items)
    {
        var ids = items.Select(m => m.Id).ToHashSet();
        var byParent = items
            .Where(m => m.ParentId is not null && ids.Contains(m.ParentId.Value))
            .ToLookup(m => m.ParentId!.Value);

        MenuItemResponse Map(Menu m) => new(m.Id, m.Label, m.Icon, m.Route, m.Order,
            byParent[m.Id].Select(Map).ToList());

        return items
            .Where(m => m.ParentId is null || !ids.Contains(m.ParentId.Value))
            .Select(Map)
            .ToList();
    }
}
