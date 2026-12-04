using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using CajaIsp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CajaIsp.Infrastructure.Repositories;

public sealed class ClientRepository(CajaIspDbContext db) : IClientRepository
{
    public Task<Client?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Clients.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<Client?> GetByIdentificationAsync(string identification, CancellationToken ct = default) =>
        db.Clients.FirstOrDefaultAsync(c => c.Identification == identification, ct);

    public async Task<(IReadOnlyList<Client> Items, int Total)> SearchAsync(ClientFilter filter, CancellationToken ct = default)
    {
        var query = db.Clients.AsNoTracking();
        if (filter.IsActive is { } active) query = query.Where(c => c.IsActive == active);
        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            var text = filter.Text.Trim();
            query = query.Where(c => c.Identification.Contains(text) || c.Names.Contains(text)
                || c.Lastnames.Contains(text) || c.Email.Contains(text));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(c => c.Lastnames).ThenBy(c => c.Names)
            .Skip(filter.Skip).Take(filter.Take).ToListAsync(ct);
        return (items, total);
    }

    public Task<bool> IdentificationExistsAsync(string identification, CancellationToken ct = default) =>
        db.Clients.AnyAsync(c => c.Identification == identification, ct);

    public async Task<IReadOnlySet<string>> GetExistingIdentificationsAsync(IReadOnlyCollection<string> identifications, CancellationToken ct = default) =>
        (await db.Clients.Where(c => identifications.Contains(c.Identification))
            .Select(c => c.Identification).ToListAsync(ct)).ToHashSet();

    public void Add(Client client) => db.Clients.Add(client);
}
