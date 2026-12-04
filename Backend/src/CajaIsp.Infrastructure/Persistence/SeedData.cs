using CajaIsp.Domain;
using CajaIsp.Domain.Entities;

namespace CajaIsp.Infrastructure.Persistence;

/// <summary>
/// Datos semilla incluidos en la migración (HasData). Los usuarios NO se siembran aquí porque su
/// correo/identificación se cifran con claves de configuración: los crea un seeder en el arranque.
/// </summary>
internal static class SeedData
{
    private static readonly DateTime SeedDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static readonly Role[] Roles =
    [
        new(Domain.Roles.AdminId, Domain.Roles.Admin),
        new(Domain.Roles.GestorId, Domain.Roles.Gestor),
        new(Domain.Roles.CajeroId, Domain.Roles.Cajero),
        new(Domain.Roles.ClienteId, Domain.Roles.Cliente),
    ];

    public static readonly UserStatus[] UserStatuses =
    [
        new(Domain.UserStatuses.Active, "Activo"),
        new(Domain.UserStatuses.Inactive, "Inactivo"),
        new(Domain.UserStatuses.Blocked, "Bloqueado"),
        new(Domain.UserStatuses.Pending, "Pendiente de aprobación"),
    ];

    public static readonly ContractStatus[] ContractStatuses =
    [
        new(Domain.ContractStatuses.Active, "Contrato vigente"),
        new(Domain.ContractStatuses.Substituted, "Contrato sustituido"),
        new(Domain.ContractStatuses.Renewal, "Renovación de servicio"),
        new(Domain.ContractStatuses.Cancelled, "Contrato cancelado"),
    ];

    public static readonly AttentionType[] AttentionTypes =
    [
        new(Domain.AttentionTypes.CustomerService, "Atención al cliente"),
        new(Domain.AttentionTypes.ServicePayment, "Pago de servicio"),
        new(Domain.AttentionTypes.ServiceChange, "Cambio de servicio"),
        new(Domain.AttentionTypes.PaymentMethodChange, "Cambio de forma de pago"),
        new(Domain.AttentionTypes.ContractCancellation, "Cancelación de contrato"),
    ];

    public static readonly AttentionStatus[] AttentionStatuses =
    [
        new(Domain.AttentionStatuses.InProgress, "En proceso"),
        new(Domain.AttentionStatuses.Completed, "Finalizada"),
        new(Domain.AttentionStatuses.Cancelled, "Cancelada"),
    ];

    public static readonly PaymentMethod[] PaymentMethods =
    [
        new(1, "Efectivo"),
        new(2, "Tarjeta de crédito"),
        new(3, "Tarjeta de débito"),
        new(4, "Transferencia bancaria"),
        new(5, "Débito automático"),
    ];

    // Las rutas deben coincidir con las rutas lazy del frontend (sidebar construido desde GET /api/menu).
    public static readonly Menu[] Menus =
    [
        new(1, "Inicio", "pi pi-home", "/home", 1),
        new(2, "Dashboard", "pi pi-chart-bar", "/dashboard", 2),
        new(3, "Usuarios", "pi pi-users", "/users", 3),
        new(4, "Cajas", "pi pi-briefcase", "/cashes", 4),
        new(5, "Turnos", "pi pi-ticket", "/turns", 5),
        new(6, "Procesos de caja", "pi pi-wallet", "/cashier", 6),
        new(7, "Clientes", "pi pi-id-card", "/clients", 7),
        new(8, "Servicios", "pi pi-wifi", "/services", 8),
    ];

    public static readonly RoleMenu[] RoleMenus =
    [
        // ADMIN: inicio, dashboard, usuarios, cajas, servicios
        new(Domain.Roles.AdminId, 1), new(Domain.Roles.AdminId, 2), new(Domain.Roles.AdminId, 3),
        new(Domain.Roles.AdminId, 4), new(Domain.Roles.AdminId, 8),
        // GESTOR: inicio, usuarios (crea pendientes), cajas (asigna cajeros), turnos
        new(Domain.Roles.GestorId, 1), new(Domain.Roles.GestorId, 3), new(Domain.Roles.GestorId, 4),
        new(Domain.Roles.GestorId, 5),
        // CAJERO: inicio, procesos de caja, clientes
        new(Domain.Roles.CajeroId, 1), new(Domain.Roles.CajeroId, 6), new(Domain.Roles.CajeroId, 7),
    ];

    public static readonly object[] Cashes =
    [
        new { Id = 1, Description = "Caja 1", Active = true, IsDeleted = false, CreatedAt = SeedDate },
        new { Id = 2, Description = "Caja 2", Active = true, IsDeleted = false, CreatedAt = SeedDate },
    ];

    public static readonly object[] Services =
    [
        new { Id = 1, Name = "Plan Básico", Description = "Internet de fibra óptica para uso básico: navegación, correo y redes sociales.", SpeedMbps = 100, Price = 20.00m, IsDeleted = false, CreatedAt = SeedDate },
        new { Id = 2, Name = "Plan Hogar", Description = "Internet de fibra óptica para el hogar: streaming HD y teletrabajo.", SpeedMbps = 300, Price = 30.00m, IsDeleted = false, CreatedAt = SeedDate },
        new { Id = 3, Name = "Plan Pro", Description = "Internet de fibra óptica de alto rendimiento: gaming, 4K y múltiples dispositivos.", SpeedMbps = 600, Price = 45.00m, IsDeleted = false, CreatedAt = SeedDate },
    ];

    public static readonly object[] Devices =
    [
        new { Id = 1, Name = "ONT fibra óptica", ServiceId = 1, IsDeleted = false, CreatedAt = SeedDate },
        new { Id = 2, Name = "Router WiFi 5", ServiceId = 1, IsDeleted = false, CreatedAt = SeedDate },
        new { Id = 3, Name = "ONT fibra óptica", ServiceId = 2, IsDeleted = false, CreatedAt = SeedDate },
        new { Id = 4, Name = "Router WiFi 6", ServiceId = 2, IsDeleted = false, CreatedAt = SeedDate },
        new { Id = 5, Name = "ONT fibra óptica", ServiceId = 3, IsDeleted = false, CreatedAt = SeedDate },
        new { Id = 6, Name = "Router WiFi 6 Mesh", ServiceId = 3, IsDeleted = false, CreatedAt = SeedDate },
        new { Id = 7, Name = "Repetidor Mesh", ServiceId = 3, IsDeleted = false, CreatedAt = SeedDate },
    ];
}
