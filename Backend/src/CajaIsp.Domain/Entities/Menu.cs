namespace CajaIsp.Domain.Entities;

/// <summary>Tabla <c>menu</c>: opciones de navegación del frontend (el sidebar se construye desde BD).</summary>
public class Menu
{
    public int Id { get; private set; }
    public string Label { get; private set; } = null!;
    public string? Icon { get; private set; }
    public string? Route { get; private set; }
    public int? ParentId { get; private set; }
    public int Order { get; private set; }

    private Menu() { }

    public Menu(int id, string label, string? icon, string? route, int order, int? parentId = null)
    {
        Id = id; Label = label; Icon = icon; Route = route; Order = order; ParentId = parentId;
    }
}

/// <summary>Tabla <c>rol_menu</c>: qué opciones de menú ve cada rol.</summary>
public class RoleMenu
{
    public int RoleId { get; private set; }
    public int MenuId { get; private set; }
    public Menu? Menu { get; private set; }

    private RoleMenu() { }
    public RoleMenu(int roleId, int menuId) { RoleId = roleId; MenuId = menuId; }
}
