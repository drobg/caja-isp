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
               where r.Name == roleName
               orderby rm.Menu!.Order, rm.Menu.Id
               select rm.Menu!)
            .AsNoTracking()
            .ToListAsync(ct);
}
