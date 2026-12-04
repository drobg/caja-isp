using CajaIsp.Application.Clients;
using CajaIsp.Application.Common;
using CajaIsp.Application.Contracts;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;

namespace CajaIsp.Tests.Application;

/// <summary>Contratos (alta, pagos, sustitución, validación del alta), ciclo de vida del turno y día de negocio en hora de Ecuador.</summary>
public class ContractTurnAndCalendarTests
{
    private static Client NewClient() => Client.Create("Ana", "Pérez", "0912345678", "ana@correo.com", "0991234567",
        "Av. 9 de Octubre 123 y Boyacá", "Frente al parque Centenario");

    private static CreateClientRequest NewClientRequest(string identification = "0912345678") => new("Ana", "Pérez", identification,
        "ana@correo.com", "0991234567", "Av. 9 de Octubre 123 y Boyacá", "Frente al parque Centenario");

    [Fact]
    public void Contratar_con_cliente_nuevo_enlaza_la_entidad_para_guardar_todo_junto()
    {
        var client = NewClient();
        var now = new DateTime(2026, 12, 4, 15, 0, 0, DateTimeKind.Utc);

        var contract = Contract.Create(client, serviceId: 1, paymentMethodId: 1, now, now.AddMonths(12));

        Assert.Same(client, contract.Client);
        Assert.Equal(ContractStatuses.Active, contract.StatusId);
        Assert.Equal(now.AddMonths(12), contract.EndDate);
    }

    [Fact]
    public void No_se_puede_contratar_con_cliente_inactivo()
    {
        var client = NewClient();
        client.SetActive(false);
        var now = DateTime.UtcNow;
        Assert.Throws<DomainException>(() => Contract.Create(client, 1, 1, now, now.AddMonths(12)));
    }

    [Fact]
    public void Pago_solo_en_contratos_vigentes_y_con_monto_positivo()
    {
        var now = DateTime.UtcNow;
        var contract = Contract.Create(1, 1, 1, now, now.AddMonths(12));

        Assert.Equal(25.50m, Payment.Register(contract, 25.499m, now).Amount);
        Assert.Throws<DomainException>(() => Payment.Register(contract, 0, now));

        contract.Cancel(now);
        Assert.Throws<DomainException>(() => Payment.Register(contract, 20, now));
    }

    [Fact]
    public void Contrato_sustituido_no_admite_mas_cambios()
    {
        var now = DateTime.UtcNow;
        var contract = Contract.Create(1, 1, 1, now, now.AddMonths(12));
        var renewal = contract.ChangeService(2, now);

        Assert.Equal(ContractStatuses.Renewal, renewal.StatusId);
        Assert.Throws<DomainException>(() => contract.ChangeService(3, now));
        Assert.Throws<DomainException>(() => contract.Cancel(now));
        renewal.Cancel(now); // el contrato REN sí sigue vigente
        Assert.Equal(ContractStatuses.Cancelled, renewal.StatusId);
    }

    [Fact]
    public void Turno_llamado_se_atiende_y_ya_no_se_puede_anular()
    {
        var turn = Turn.Create("PS0001", AttentionTypes.ServicePayment, cashId: 1, gestorUserId: 2, DateTime.UtcNow);

        turn.Call();
        Assert.Equal(TurnStatuses.Called, turn.Status);
        Assert.Throws<DomainException>(turn.Call);
        Assert.Throws<DomainException>(() => turn.Reassign(2)); // solo pendientes

        turn.MarkAttended(cashierUserId: 3, DateTime.UtcNow);
        Assert.Equal(TurnStatuses.Attended, turn.Status);
        Assert.Equal(3, turn.AttendedBy);
        Assert.Throws<DomainException>(turn.Cancel);
    }

    [Fact]
    public void Dia_de_negocio_en_hora_de_Ecuador()
    {
        var (from, to) = BusinessCalendar.DayRangeUtc(new DateOnly(2026, 12, 4));
        Assert.Equal(new DateTime(2026, 12, 4, 5, 0, 0, DateTimeKind.Utc), from); // 00:00 en Ecuador = 05:00 UTC
        Assert.Equal(from.AddDays(1), to);

        // 2026-12-05 02:00 UTC todavía es 4 de diciembre en Ecuador.
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 12, 5, 2, 0, 0, TimeSpan.Zero));
        Assert.Equal(new DateOnly(2026, 12, 4), BusinessCalendar.Today(clock));
    }

    [Theory]
    [InlineData(true, false, true)]   // solo clientId
    [InlineData(false, true, true)]   // solo datos del cliente nuevo
    [InlineData(true, true, false)]   // ambos: ambiguo
    [InlineData(false, false, false)] // ninguno
    public void Contratar_exige_clientId_o_datos_del_cliente_pero_no_ambos(bool withId, bool withData, bool valid)
    {
        var validator = new CreateContractRequestValidator(new CreateClientRequestValidator());
        var request = new CreateContractRequest(withId ? 5 : null, withData ? NewClientRequest() : null, ServiceId: 1, PaymentMethodId: 1);
        Assert.Equal(valid, validator.Validate(request).IsValid);
    }

    [Fact]
    public void Contratar_valida_los_datos_del_cliente_nuevo_con_las_reglas_del_cliente()
    {
        var validator = new CreateContractRequestValidator(new CreateClientRequestValidator());
        var request = new CreateContractRequest(null, NewClientRequest() with { PhoneNumber = "0812345678" }, 1, 1);

        var result = validator.Validate(request);

        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("09"));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
