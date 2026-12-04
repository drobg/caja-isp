using CajaIsp.Domain;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using CajaIsp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CajaIsp.Infrastructure.Repositories;

public sealed class CashRepository(CajaIspDbContext db) : ICashRepository
{
    public async Task<Cash?> GetWithAssignmentsAsync(int id, CancellationToken ct = default)
    {
        // IgnoreQueryFilters para traer también las asignaciones eliminadas (se restauran al reasignar);
        // por eso el filtro de la propia caja se aplica a mano.
        var cash = await db.Cashes.IgnoreQueryFilters()
            .Include(c => c.Assignments).ThenInclude(a => a.User)
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted, ct);
        return cash;
    }

    public async Task<IReadOnlyList<Cash>> ListAsync(int? assignedUserId = null, CancellationToken ct = default)
    {
        var query = db.Cashes.AsNoTracking()
            .Include(c => c.Assignments).ThenInclude(a => a.User)
            .AsQueryable();
        if (assignedUserId is { } userId)
            query = query.Where(c => c.Assignments.Any(a => a.UserId == userId));
        return await query.OrderBy(c => c.Description).ToListAsync(ct);
    }

    public Task<bool> DescriptionExistsAsync(string description, int? excludeId = null, CancellationToken ct = default) =>
        db.Cashes.AnyAsync(c => c.Description == description && (excludeId == null || c.Id != excludeId), ct);

    public Task<bool> HasPendingTurnsAsync(int cashId, CancellationToken ct = default) =>
        db.Turns.AnyAsync(t => t.CashId == cashId && (t.Status == TurnStatuses.Pending || t.Status == TurnStatuses.Called), ct);

    public async Task<IReadOnlyList<UserCash>> GetAssignmentsByUserAsync(int userId, CancellationToken ct = default) =>
        await db.UserCashes.Where(a => a.UserId == userId).ToListAsync(ct);

    public void Add(Cash cash) => db.Cashes.Add(cash);
}
