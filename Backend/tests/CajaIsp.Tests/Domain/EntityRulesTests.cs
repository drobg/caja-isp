using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;

namespace CajaIsp.Tests.Domain;

public class EntityRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 4, 15, 0, 0, DateTimeKind.Utc);

    private static User NewUser(string? creatorRole, int roleId = Roles.CajeroId) => User.Create(
        "cajero01", "Juan", "Pérez", "juan@test.com", "h-email", "0912345678", "h-id",
        "bcrypt-hash", roleId, creatorRole, creatorId: 1, Now);

    [Fact]
    public void Usuario_creado_por_admin_queda_activo_y_aprobado()
    {
        var user = NewUser(Roles.Admin);
        Assert.Equal(UserStatuses.Active, user.StatusId);
        Assert.Equal(1, user.ApprovedBy);
    }

    [Fact]
    public void Usuario_creado_por_gestor_queda_pendiente_hasta_aprobacion()
    {
        var user = NewUser(Roles.Gestor);
        Assert.Equal(UserStatuses.Pending, user.StatusId);
        Assert.Null(user.ApprovedAt);

        user.Approve(adminId: 1, Now);
        Assert.Equal(UserStatuses.Active, user.StatusId);
        Assert.Equal(Now, user.ApprovedAt);
    }

    [Fact]
    public void No_se_puede_crear_usuario_admin_desde_la_aplicacion() =>
        Assert.Throws<DomainException>(() => NewUser(Roles.Admin, Roles.AdminId));

    [Fact]
    public void Seed_aplica_la_misma_regla_de_username_que_la_app()
    {
        var seed = User.CreateSeed("admin001", "Administrador", "General", "admin001@cajaisp.local", "h",
            "0900000001", "h", "bcrypt", Roles.AdminId, Now);
        Assert.Equal(UserStatuses.Active, seed.StatusId);
        Assert.Equal("ADMIN001", seed.UsernameNormalized);

        // 7 caracteres: rechazado tanto en el seed como en la app.
        Assert.Throws<DomainException>(() => User.CreateSeed("admin01", "A", "B", "a@b.com", "h",
            "0900000001", "h", "bcrypt", Roles.AdminId, Now));
        Assert.Throws<DomainException>(() => User.Create("admin01", "A", "B", "a@b.com", "h", "0900000001", "h",
            "bcrypt", Roles.CajeroId, Roles.Admin, 1, Now));
    }

    [Fact]
    public void Usuario_se_bloquea_al_tercer_intento_fallido()
    {
        var user = NewUser(Roles.Admin);
        Assert.False(user.RegisterFailedLogin());
        Assert.False(user.RegisterFailedLogin());
        Assert.True(user.RegisterFailedLogin());
        Assert.Equal(UserStatuses.Blocked, user.StatusId);
        Assert.False(user.CanLogin);
    }

    [Fact]
    public void Caja_admite_maximo_dos_cajeros()
    {
        var cash = Cash.Create("Caja 1");
        cash.AssignUser(10);
        cash.AssignUser(11);
        var ex = Assert.Throws<DomainException>(() => cash.AssignUser(12));
        Assert.True(ex.IsConflict);

        cash.UnassignUser(10);
        cash.AssignUser(12); // se liberó un cupo
        Assert.True(cash.IsAssigned(12));
        Assert.False(cash.IsAssigned(10));
    }

    [Fact]
    public void Cambio_de_servicio_sustituye_contrato_y_mantiene_fecha_fin()
    {
        var end = Now.AddYears(1);
        var contract = Contract.Create(clientId: 1, serviceId: 1, paymentMethodId: 1, Now.AddMonths(-1), end);

        var renewal = contract.ChangeService(newServiceId: 2, Now);

        Assert.Equal(ContractStatuses.Substituted, contract.StatusId);
        Assert.Equal(ContractStatuses.Renewal, renewal.StatusId);
        Assert.Equal(end, renewal.EndDate);
        Assert.Equal(2, renewal.ServiceId);
        Assert.Throws<DomainException>(() => contract.ChangeService(3, Now)); // ya no está vigente
    }

    [Fact]
    public void Cancelacion_actualiza_estado_y_fecha_fin()
    {
        var contract = Contract.Create(1, 1, 1, Now.AddMonths(-1), Now.AddYears(1));
        contract.Cancel(Now);
        Assert.Equal(ContractStatuses.Cancelled, contract.StatusId);
        Assert.Equal(Now, contract.EndDate);
    }

    [Fact]
    public void Cambio_de_forma_de_pago()
    {
        var contract = Contract.Create(1, 1, 1, Now.AddMonths(-1), Now.AddYears(1));
        contract.ChangePaymentMethod(4);
        Assert.Equal(4, contract.PaymentMethodId);
        Assert.Throws<DomainException>(() => contract.ChangePaymentMethod(4));
    }

    [Fact]
    public void Turno_valida_formato_y_prefijo_del_tipo_de_atencion()
    {
        var turn = Turn.Create("PS0001", AttentionTypes.ServicePayment, cashId: 1, gestorUserId: 2, Now);
        Assert.Equal(TurnStatuses.Pending, turn.Status);

        Assert.Throws<DomainException>(() => Turn.Create("AC0001", AttentionTypes.ServicePayment, 1, 2, Now));
        Assert.Throws<DomainException>(() => Turn.Create("PS01", AttentionTypes.ServicePayment, 1, 2, Now));
    }

    [Fact]
    public void Cliente_valida_telefono_y_direccion()
    {
        Assert.Throws<DomainException>(() => Client.Create("Ana", "López", "0912345678", "ana@test.com",
            "0891234567", "Av. Principal 123 y Secundaria", "Frente al parque central"));
        Assert.Throws<DomainException>(() => Client.Create("Ana", "López", "0912345678", "ana@test.com",
            "0991234567", "Corta", "Frente al parque central"));

        var client = Client.Create("Ana", "López", "0912345678", "ana@test.com",
            "0991234567", "Av. Principal 123 y Secundaria", "Frente al parque central");
        Assert.True(client.IsActive);
    }
}
