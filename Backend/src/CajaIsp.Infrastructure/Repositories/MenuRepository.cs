using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using CajaIsp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CajaIsp.Infrastructure.Repositories;

public sealed class MenuRepository(CajaIspDbContext db) : IMenuRepository
{
    public async Task<IReadOnlyList<Menu>> GetByRoleAsync(string roleName, CancellationToken ct = default) =>
        await (from rm in db.RoleMenus
               join r in db.Roles on rm.RoleId equals r.Id
               join m in db.Menus on rm.MenuId equals m.Id
               where r.Name == roleName
               orderby m.Order, m.Id
               select m)
            .AsNoTracking()
            .ToListAsync(ct);
}
