using CajaIsp.Application.Auth;
using CajaIsp.Application.Common;
using CajaIsp.Application.Users;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;

namespace CajaIsp.Application.Dashboard;

/// <summary>Fila de <c>sp_dashboard_indicators</c>.</summary>
public sealed record IndicatorRow(string Category, string Indicator, decimal Value);

/// <summary>Consultas de indicadores resueltas en BD (función y stored procedure). Implementada en Infrastructure.</summary>
public interface IDashboardQueries
{
    /// <summary><c>dbo.fn_turns_attended_today(@userId, @role)</c>.</summary>
    Task<int> GetTurnsAttendedTodayAsync(int userId, string role, CancellationToken ct = default);

    /// <summary><c>dbo.sp_dashboard_indicators(@from, @to)</c> (fechas locales inclusivas).</summary>
    Task<IReadOnlyList<IndicatorRow>> GetIndicatorsAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
}

/// <summary>
/// Pantalla de bienvenida (todos los roles): datos del usuario, turnos atendidos hoy según el rol y,
/// para ADMIN/GESTOR, los usuarios pendientes de aprobación (GESTOR: los que él creó).
/// </summary>
public record WelcomeResponse(
    MeResponse User,
    int TurnsAttendedToday,
    string TurnsAttendedScope,
    IReadOnlyList<UserResponse>? PendingApprovals);

public record IndicatorValueResponse(string Indicator, decimal Value);

public record IndicatorCategoryResponse(string Category, string Title, IReadOnlyList<IndicatorValueResponse> Items);

public record DashboardIndicatorsResponse(DateOnly From, DateOnly To, IReadOnlyList<IndicatorCategoryResponse> Categories);

public interface IDashboardService
{
    Task<WelcomeResponse> GetWelcomeAsync(CancellationToken ct = default);
    Task<DashboardIndicatorsResponse> GetIndicatorsAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default);
}

public sealed class DashboardService(
    IDashboardQueries queries,
    IAuthService auth,
    IUserService users,
    ICurrentUser currentUser,
    TimeProvider time) : IDashboardService
{
    public const int MaxRangeDays = 366;

    private static readonly Dictionary<string, string> CategoryTitles = new()
    {
        ["USUARIOS"] = "Usuarios",
        ["ROLES"] = "Usuarios por rol",
        ["CAJAS"] = "Cajas",
        ["PERIODO"] = "Actividad del periodo",
        ["CAJA"] = "Turnos atendidos por caja",
        ["CAJERO"] = "Turnos atendidos por cajero",
        ["GESTOR"] = "Turnos asignados por gestor",
    };

    public async Task<WelcomeResponse> GetWelcomeAsync(CancellationToken ct = default)
    {
        var userId = currentUser.UserId ?? throw new AuthenticationFailedException("Usuario no autenticado.");
        var role = currentUser.Role ?? throw new AuthenticationFailedException("Usuario no autenticado.");

        var me = await auth.GetMeAsync(userId, ct);
        var attended = await queries.GetTurnsAttendedTodayAsync(userId, role, ct);
        var scope = role switch
        {
            Roles.Cajero => "Turnos que usted atendió hoy",
            Roles.Gestor => "Turnos que usted asignó y fueron atendidos hoy",
            _ => "Total de turnos atendidos hoy",
        };
        var pending = role is Roles.Admin or Roles.Gestor ? await users.GetPendingAsync(ct) : null;
        return new WelcomeResponse(me, attended, scope, pending);
    }

    /// <summary>Indicadores del ADMIN agrupados por categoría. Sin fechas: hoy (hora de Ecuador).</summary>
    public async Task<DashboardIndicatorsResponse> GetIndicatorsAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default)
    {
        var today = BusinessCalendar.Today(time);
        var start = from ?? to ?? today;
        var end = to ?? from ?? today;
        if (end < start) throw new DomainException("La fecha hasta debe ser mayor o igual a la fecha desde.");
        if (end.DayNumber - start.DayNumber >= MaxRangeDays)
            throw new DomainException($"El rango de fechas no puede superar {MaxRangeDays} días.");

        var rows = await queries.GetIndicatorsAsync(start, end, ct);
        var categories = rows
            .GroupBy(r => r.Category)
            .Select(g => new IndicatorCategoryResponse(g.Key, CategoryTitles.GetValueOrDefault(g.Key, g.Key),
                g.Select(r => new IndicatorValueResponse(r.Indicator, r.Value)).ToList()))
            .ToList();
        return new DashboardIndicatorsResponse(start, end, categories);
    }
}
