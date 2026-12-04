using CajaIsp.Application.Menus;
using CajaIsp.Domain.Entities;

namespace CajaIsp.Tests.Application;

public class MenuServiceTests
{
    [Fact]
    public void Arma_arbol_respetando_el_orden_y_los_submenus()
    {
        var items = new List<Menu>
        {
            new(1, "Inicio", "pi pi-home", "/home", 1),
            new(3, "Usuarios", "pi pi-users", null, 2),
            new(9, "Aprobaciones", null, "/users/pending", 1, parentId: 3),
        };

        var tree = MenuService.BuildTree(items);

        Assert.Equal(new[] { "Inicio", "Usuarios" }, tree.Select(t => t.Label));
        var child = Assert.Single(tree[1].Children);
        Assert.Equal("/users/pending", child.Route);
        Assert.Empty(tree[0].Children);
    }

    [Fact]
    public void Submenu_cuyo_padre_no_esta_asignado_se_muestra_como_raiz()
    {
        var items = new List<Menu> { new(9, "Aprobaciones", null, "/users/pending", 1, parentId: 3) };
        var tree = MenuService.BuildTree(items);
        Assert.Equal("Aprobaciones", Assert.Single(tree).Label);
    }
}
