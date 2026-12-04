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

    public void Add(User user) => db.Users.Add(user);
}

public sealed class CashSessionRepository(CajaIspDbContext db) : ICashSessionRepository
{
    public Task<CashSession?> GetOpenByUserAsync(int userId, CancellationToken ct = default) =>
        db.CashSessions.Include(s => s.Cash)
            .FirstOrDefaultAsync(s => s.UserId == userId && s.ClosedAt == null, ct);
}
