using CajaIsp.Application.Common;
using CajaIsp.Application.Dashboard;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;

namespace CajaIsp.Tests.Application;

/// <summary>Servicios y sus equipos (reemplazo, duplicados, baja) e indicadores del dashboard (rango de fechas y agrupación).</summary>
public class ServiceDevicesAndDashboardTests
{
    [Fact]
    public void Reemplazar_equipos_conserva_los_existentes_da_de_baja_los_quitados_y_agrega_los_nuevos()
    {
        var service = Service.Create("Plan Test", "Plan de prueba", 100, 20m);
        service.ReplaceDevices(["Router WiFi 6", "ONT"]);
        var router = service.Devices.Single(d => d.Name == "Router WiFi 6");

        service.ReplaceDevices(["router wifi 6", "Repetidor"]);

        var active = service.Devices.Where(d => !d.IsDeleted).Select(d => d.Name).ToList();
        Assert.Equal(new[] { "Router WiFi 6", "Repetidor" }, active);
        Assert.Same(router, service.Devices.Single(d => d.Name == "Router WiFi 6")); // no se recrea
        Assert.True(service.Devices.Single(d => d.Name == "ONT").IsDeleted);
    }

    [Fact]
    public void Servicio_exige_equipos_sin_repetir()
    {
        var service = Service.Create("Plan Test", "Plan de prueba", 100, 20m);
        Assert.Throws<DomainException>(() => service.ReplaceDevices([]));
        Assert.Throws<DomainException>(() => service.ReplaceDevices(["ONT", "ont"]));
    }

    [Fact]
    public void Eliminar_servicio_da_de_baja_sus_equipos()
    {
        var service = Service.Create("Plan Test", "Plan de prueba", 100, 20m);
        service.ReplaceDevices(["ONT", "Router"]);
        service.SoftDelete();
        Assert.True(service.IsDeleted);
        Assert.All(service.Devices, d => Assert.True(d.IsDeleted));
    }

    [Fact]
    public async Task Indicadores_sin_fechas_usan_hoy_y_agrupan_por_categoria()
    {
        var queries = new FakeQueries();
        var service = NewDashboard(queries, new DateTimeOffset(2026, 12, 5, 2, 0, 0, TimeSpan.Zero)); // 4/12 en Ecuador

        var result = await service.GetIndicatorsAsync(null, null);

        Assert.Equal(new DateOnly(2026, 12, 4), result.From);
        Assert.Equal(result.From, result.To);
        Assert.Equal((result.From, result.To), queries.LastRange);
        Assert.Equal(new[] { "USUARIOS", "CAJA" }, result.Categories.Select(c => c.Category));
        Assert.Equal("Turnos atendidos por caja", result.Categories[1].Title);
        Assert.Equal(2, result.Categories[0].Items.Count);
    }

    [Fact]
    public async Task Indicadores_validan_el_rango_de_fechas()
    {
        var service = NewDashboard(new FakeQueries(), DateTimeOffset.UtcNow);
        await Assert.ThrowsAsync<DomainException>(() => service.GetIndicatorsAsync(new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 1)));
        await Assert.ThrowsAsync<DomainException>(() => service.GetIndicatorsAsync(new DateOnly(2025, 1, 1), new DateOnly(2026, 12, 31)));
        var single = await service.GetIndicatorsAsync(new DateOnly(2026, 12, 1), null); // solo "desde": un día
        Assert.Equal(single.From, single.To);
    }

    // Los indicadores no usan auth/users (solo la bienvenida), por eso se pasan null.
    private static DashboardService NewDashboard(IDashboardQueries queries, DateTimeOffset now) =>
        new(queries, null!, null!, new AdminUser(), new FixedTimeProvider(now));

    private sealed class FakeQueries : IDashboardQueries
    {
        public (DateOnly, DateOnly) LastRange { get; private set; }

        public Task<int> GetTurnsAttendedTodayAsync(int userId, string role, CancellationToken ct = default) => Task.FromResult(0);

        public Task<IReadOnlyList<IndicatorRow>> GetIndicatorsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
        {
            LastRange = (from, to);
            return Task.FromResult<IReadOnlyList<IndicatorRow>>(
            [
                new("USUARIOS", "Total", 4),
                new("USUARIOS", "Activos", 4),
                new("CAJA", "Caja 1", 3),
            ]);
        }
    }

    private sealed class AdminUser : ICurrentUser
    {
        public int? UserId => 1;
        public string? Username => "admin001";
        public string? Role => Roles.Admin;
        public int? CashId => null;
        public bool IsAuthenticated => true;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
