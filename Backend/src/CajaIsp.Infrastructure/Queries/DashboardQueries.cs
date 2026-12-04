using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using CajaIsp.Application.Dashboard;
using CajaIsp.Domain.Common;
using CajaIsp.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CajaIsp.Infrastructure.Queries;

/// <summary>Indicadores calculados en SQL Server: <c>fn_turns_attended_today</c> y <c>sp_dashboard_indicators</c>.</summary>
public sealed class DashboardQueries(CajaIspDbContext db) : IDashboardQueries
{
    public async Task<int> GetTurnsAttendedTodayAsync(int userId, string role, CancellationToken ct = default) =>
        // SqlQuery con interpolación: EF lo convierte en parámetros (@p0, @p1), sin concatenar SQL.
        await db.Database
            .SqlQuery<int>($"SELECT dbo.fn_turns_attended_today({userId}, {role}) AS [Value]")
            .SingleAsync(ct);

    public async Task<IReadOnlyList<IndicatorRow>> GetIndicatorsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var fromParam = new SqlParameter("@from", SqlDbType.Date) { Value = from.ToDateTime(TimeOnly.MinValue) };
        var toParam = new SqlParameter("@to", SqlDbType.Date) { Value = to.ToDateTime(TimeOnly.MinValue) };
        try
        {
            // EXEC no es componible: se materializa directamente con ToListAsync.
            var rows = await db.Database
                .SqlQueryRaw<IndicatorSqlRow>("EXEC dbo.sp_dashboard_indicators @from, @to", fromParam, toParam)
                .ToListAsync(ct);
            return rows.Select(r => new IndicatorRow(r.Category, r.Indicator, r.Value)).ToList();
        }
        catch (SqlException ex) when (ex.Number == 50010)
        {
            throw new DomainException(ex.Message);
        }
    }
}

/// <summary>Fila cruda del result set de <c>sp_dashboard_indicators</c> (columnas category, indicator, value).</summary>
internal sealed class IndicatorSqlRow
{
    [Column("category")] public string Category { get; set; } = string.Empty;
    [Column("indicator")] public string Indicator { get; set; } = string.Empty;
    [Column("value")] public decimal Value { get; set; }
}
