using System.Data;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using CajaIsp.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CajaIsp.Infrastructure.Repositories;

public sealed class TurnRepository(CajaIspDbContext db) : ITurnRepository
{
    private IQueryable<Turn> WithDetails => db.Turns.Include(t => t.Cash).Include(t => t.AttentionType);

    public Task<Turn?> GetByIdAsync(int id, CancellationToken ct = default) =>
        WithDetails.FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<(IReadOnlyList<Turn> Items, int Total)> SearchAsync(TurnFilter filter, CancellationToken ct = default)
    {
        var query = WithDetails.AsNoTracking();
        if (filter.FromUtc is { } from) query = query.Where(t => t.Date >= from);
        if (filter.ToUtc is { } to) query = query.Where(t => t.Date < to);
        if (filter.CashId is { } cashId) query = query.Where(t => t.CashId == cashId);
        if (filter.Status is { } status) query = query.Where(t => t.Status == status);
        if (filter.AttentionTypeId is { } type) query = query.Where(t => t.AttentionTypeId == type);
        if (filter.GestorUserId is { } gestor) query = query.Where(t => t.GestorUserId == gestor);

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
            .Skip(filter.Skip).Take(filter.Take).ToListAsync(ct);
        return (items, total);
    }

    public async Task<IReadOnlyList<Turn>> GetQueueAsync(int cashId, CancellationToken ct = default) =>
        await WithDetails.AsNoTracking()
            .Where(t => t.CashId == cashId && (t.Status == TurnStatuses.Pending || t.Status == TurnStatuses.Called))
            .OrderBy(t => t.Date).ThenBy(t => t.Id)
            .ToListAsync(ct);

    public async Task<string> GenerateCodeAsync(string attentionTypeId, CancellationToken ct = default)
    {
        var type = new SqlParameter("@attentiontypeid", SqlDbType.VarChar, 3) { Value = attentionTypeId };
        var code = new SqlParameter("@code", SqlDbType.VarChar, 6) { Direction = ParameterDirection.Output };
        try
        {
            await db.Database.ExecuteSqlRawAsync("EXEC dbo.sp_generate_turn_code @attentiontypeid, @code OUTPUT", [type, code], ct);
        }
        catch (SqlException ex) when (ex.Number is >= 50001 and <= 50003)
        {
            // Errores de negocio lanzados por el SP (THROW 5000x): tipo inexistente o límite diario alcanzado.
            throw new DomainException(ex.Message, isConflict: ex.Number == 50003);
        }
        return code.Value as string ?? throw new InvalidOperationException("sp_generate_turn_code no devolvió el código.");
    }

    public void Add(Turn turn) => db.Turns.Add(turn);
    public void AddAttention(Attention attention) => db.Attentions.Add(attention);
}
