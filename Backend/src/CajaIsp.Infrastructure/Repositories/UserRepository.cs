using CajaIsp.Domain;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using CajaIsp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CajaIsp.Infrastructure.Repositories;

public sealed class UserRepository(CajaIspDbContext db) : IUserRepository
{
    private IQueryable<User> WithDetails => db.Users.Include(u => u.Role).Include(u => u.Status);

    public Task<User?> GetByUsernameAsync(string usernameNormalized, CancellationToken ct = default) =>
        WithDetails.FirstOrDefaultAsync(u => u.UsernameNormalized == usernameNormalized, ct);

    public Task<User?> GetByIdAsync(int id, CancellationToken ct = default) =>
        WithDetails.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByEmailHashAsync(string emailHash, CancellationToken ct = default) =>
        WithDetails.FirstOrDefaultAsync(u => u.EmailHash == emailHash, ct);

    public Task<User?> GetByResetTokenHashAsync(string tokenHash, CancellationToken ct = default) =>
        WithDetails.FirstOrDefaultAsync(u => u.ResetTokenHash == tokenHash, ct);

    public Task<bool> HasActiveSessionAsync(int id, CancellationToken ct = default) =>
        db.Users.AsNoTracking().AnyAsync(u => u.Id == id && u.IsSessionActive && u.StatusId == UserStatuses.Active, ct);

    public async Task<(IReadOnlyList<User> Items, int Total)> SearchAsync(UserFilter filter, CancellationToken ct = default)
    {
        var query = WithDetails.AsNoTracking();

        if (filter.AllowedRoleIds is { Count: > 0 } roles) query = query.Where(u => roles.Contains(u.RoleId));
        if (filter.RoleId is { } roleId) query = query.Where(u => u.RoleId == roleId);
        if (filter.StatusId is { } status) query = query.Where(u => u.StatusId == status);
        if (filter.CreatedBy is { } createdBy) query = query.Where(u => u.CreatedBy == createdBy);
        if (filter.EmailHash is { } emailHash) query = query.Where(u => u.EmailHash == emailHash);
        if (filter.IdentificationHash is { } idHash) query = query.Where(u => u.IdentificationHash == idHash);
        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            var text = filter.Text.Trim();
            var upper = text.ToUpperInvariant();
            query = query.Where(u => u.UsernameNormalized.Contains(upper)
                || u.Names.Contains(text) || u.Lastnames.Contains(text));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(u => u.StatusId == UserStatuses.Pending ? 0 : 1) // pendientes primero
            .ThenBy(u => u.Username)
            .Skip(filter.Skip).Take(filter.Take)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<bool> UsernameExistsAsync(string usernameNormalized, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.UsernameNormalized == usernameNormalized, ct);

    public Task<bool> EmailHashExistsAsync(string emailHash, int? excludeUserId = null, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.EmailHash == emailHash && (excludeUserId == null || u.Id != excludeUserId), ct);

    public Task<bool> IdentificationHashExistsAsync(string identificationHash, int? excludeUserId = null, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.IdentificationHash == identificationHash && (excludeUserId == null || u.Id != excludeUserId), ct);

    public async Task<ExistingUserKeys> GetExistingKeysAsync(
        IReadOnlyCollection<string> usernamesNormalized,
        IReadOnlyCollection<string> emailHashes,
        IReadOnlyCollection<string> identificationHashes,
        CancellationToken ct = default)
    {
        var usernames = await db.Users.Where(u => usernamesNormalized.Contains(u.UsernameNormalized))
            .Select(u => u.UsernameNormalized).ToListAsync(ct);
        var emails = await db.Users.Where(u => emailHashes.Contains(u.EmailHash))
            .Select(u => u.EmailHash).ToListAsync(ct);
        var ids = await db.Users.Where(u => identificationHashes.Contains(u.IdentificationHash))
            .Select(u => u.IdentificationHash).ToListAsync(ct);
        return new ExistingUserKeys(usernames.ToHashSet(), emails.ToHashSet(), ids.ToHashSet());
    }

    public async Task<IReadOnlyDictionary<int, string>> GetUsernamesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        // Incluye eliminados: el creador/aprobador puede haber sido dado de baja después.
        await db.Users.IgnoreQueryFilters().AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Username, ct);

    public void Add(User user) => db.Users.Add(user);
}

public sealed class CashSessionRepository(CajaIspDbContext db) : ICashSessionRepository
{
    public Task<CashSession?> GetOpenByUserAsync(int userId, CancellationToken ct = default) =>
        db.CashSessions.Include(s => s.Cash)
            .FirstOrDefaultAsync(s => s.UserId == userId && s.ClosedAt == null, ct);

    public Task<CashSession?> GetOpenByCashAsync(int cashId, CancellationToken ct = default) =>
        db.CashSessions.Include(s => s.User).Include(s => s.Cash)
            .FirstOrDefaultAsync(s => s.CashId == cashId && s.ClosedAt == null, ct);

    public async Task<IReadOnlyList<CashSession>> GetOpenByCashesAsync(IReadOnlyCollection<int> cashIds, CancellationToken ct = default) =>
        await db.CashSessions.Include(s => s.User).AsNoTracking()
            .Where(s => cashIds.Contains(s.CashId) && s.ClosedAt == null)
            .ToListAsync(ct);

    public void Add(CashSession session) => db.CashSessions.Add(session);
}
