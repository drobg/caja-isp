-- =============================================================================
-- Caja ISP: esquema completo + seed (SQL Server 2022)
-- Crea la base CajaIsp con tablas, índices, catálogos, menús por rol, servicios con
-- equipos, cajas, stored procedures/funciones y los usuarios iniciales.
--
-- Generado a partir de la migración InitialCreate (dotnet ef migrations script --idempotent);
-- los stored procedures/funciones son los mismos Backend/Database/0*.sql, cada uno en su lote.
-- Idempotente: registra la migración en __EFMigrationsHistory (la API no la vuelve a aplicar)
-- y no duplica datos si se ejecuta de nuevo.
--
-- Ejecutar con sqlcmd (o SSMS / Azure Data Studio):
--   sqlcmd -S localhost -U sa -P '<contraseña>' -C -i CajaIsp_schema_seed.sql
-- =============================================================================
IF DB_ID(N'CajaIsp') IS NULL
    CREATE DATABASE CajaIsp;
GO

USE CajaIsp;
GO

-- sqlcmd usa QUOTED_IDENTIFIER OFF por defecto; los índices filtrados (únicos con is_deleted = 0)
-- y los SPs necesitan estas opciones en ON, igual que SSMS y EF Core.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

-- -----------------------------------------------------------------------------
-- Esquema y datos de catálogo (migración InitialCreate)
-- -----------------------------------------------------------------------------
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [attentionstatus] (
        [statusid] int NOT NULL,
        [description] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_attentionstatus] PRIMARY KEY ([statusid])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [attentiontype] (
        [attentiontypeid] varchar(3) NOT NULL,
        [description] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_attentiontype] PRIMARY KEY ([attentiontypeid])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [cash] (
        [cashid] int NOT NULL IDENTITY,
        [cashdescription] nvarchar(50) NOT NULL,
        [active] bit NOT NULL,
        [is_deleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [created_at] datetime2 NOT NULL,
        [updated_at] datetime2 NULL,
        [created_by] int NULL,
        [updated_by] int NULL,
        CONSTRAINT [PK_cash] PRIMARY KEY ([cashid])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [client] (
        [clientid] int NOT NULL IDENTITY,
        [name] nvarchar(50) NOT NULL,
        [lastname] nvarchar(50) NOT NULL,
        [identification] varchar(13) NOT NULL,
        [email] nvarchar(120) NOT NULL,
        [phonenumber] varchar(13) NOT NULL,
        [address] nvarchar(100) NOT NULL,
        [referenceaddress] nvarchar(100) NOT NULL,
        [is_active] bit NOT NULL DEFAULT CAST(1 AS bit),
        [is_deleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [created_at] datetime2 NOT NULL,
        [updated_at] datetime2 NULL,
        [created_by] int NULL,
        [updated_by] int NULL,
        CONSTRAINT [PK_client] PRIMARY KEY ([clientid])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [menu] (
        [menuid] int NOT NULL,
        [label] nvarchar(50) NOT NULL,
        [icon] varchar(50) NULL,
        [route] varchar(100) NULL,
        [parent_id] int NULL,
        [order] int NOT NULL,
        CONSTRAINT [PK_menu] PRIMARY KEY ([menuid]),
        CONSTRAINT [FK_menu_menu_parent_id] FOREIGN KEY ([parent_id]) REFERENCES [menu] ([menuid]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [methodpayment] (
        [methodpaymentid] int NOT NULL,
        [description] nvarchar(50) NOT NULL,
        CONSTRAINT [PK_methodpayment] PRIMARY KEY ([methodpaymentid])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [rol] (
        [rolid] int NOT NULL,
        [rolname] varchar(50) NOT NULL,
        CONSTRAINT [PK_rol] PRIMARY KEY ([rolid])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [service] (
        [serviceid] int NOT NULL IDENTITY,
        [servicename] nvarchar(100) NOT NULL,
        [servicedescription] nvarchar(150) NOT NULL,
        [speed_mbps] int NOT NULL,
        [price] decimal(10,2) NOT NULL,
        [is_deleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [created_at] datetime2 NOT NULL,
        [updated_at] datetime2 NULL,
        [created_by] int NULL,
        [updated_by] int NULL,
        CONSTRAINT [PK_service] PRIMARY KEY ([serviceid])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [statuscontract] (
        [statusid] varchar(3) NOT NULL,
        [description] nvarchar(50) NOT NULL,
        CONSTRAINT [PK_statuscontract] PRIMARY KEY ([statusid])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [userstatus] (
        [statusid] varchar(3) NOT NULL,
        [description] nvarchar(50) NOT NULL,
        CONSTRAINT [PK_userstatus] PRIMARY KEY ([statusid])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [turn_sequence] (
        [attentiontypeid] varchar(3) NOT NULL,
        [seq_date] date NOT NULL,
        [last_value] int NOT NULL,
        CONSTRAINT [PK_turn_sequence] PRIMARY KEY ([attentiontypeid], [seq_date]),
        CONSTRAINT [FK_turn_sequence_attentiontype_attentiontypeid] FOREIGN KEY ([attentiontypeid]) REFERENCES [attentiontype] ([attentiontypeid]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [rol_menu] (
        [rol_rolid] int NOT NULL,
        [menu_menuid] int NOT NULL,
        CONSTRAINT [PK_rol_menu] PRIMARY KEY ([rol_rolid], [menu_menuid]),
        CONSTRAINT [FK_rol_menu_menu_menu_menuid] FOREIGN KEY ([menu_menuid]) REFERENCES [menu] ([menuid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_rol_menu_rol_rol_rolid] FOREIGN KEY ([rol_rolid]) REFERENCES [rol] ([rolid]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [device] (
        [deviceid] int NOT NULL IDENTITY,
        [devicename] nvarchar(50) NOT NULL,
        [service_serviceid] int NOT NULL,
        [is_deleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [created_at] datetime2 NOT NULL,
        [updated_at] datetime2 NULL,
        [created_by] int NULL,
        [updated_by] int NULL,
        CONSTRAINT [PK_device] PRIMARY KEY ([deviceid]),
        CONSTRAINT [FK_device_service_service_serviceid] FOREIGN KEY ([service_serviceid]) REFERENCES [service] ([serviceid]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [contract] (
        [contractid] int NOT NULL IDENTITY,
        [startdate] datetime2 NOT NULL,
        [enddate] datetime2 NOT NULL,
        [service_serviceid] int NOT NULL,
        [statuscontract_statusid] varchar(3) NOT NULL,
        [client_clientid] int NOT NULL,
        [methodpayment_methodpaymentid] int NOT NULL,
        [is_deleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [created_at] datetime2 NOT NULL,
        [updated_at] datetime2 NULL,
        [created_by] int NULL,
        [updated_by] int NULL,
        CONSTRAINT [PK_contract] PRIMARY KEY ([contractid]),
        CONSTRAINT [FK_contract_client_client_clientid] FOREIGN KEY ([client_clientid]) REFERENCES [client] ([clientid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_contract_methodpayment_methodpayment_methodpaymentid] FOREIGN KEY ([methodpayment_methodpaymentid]) REFERENCES [methodpayment] ([methodpaymentid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_contract_service_service_serviceid] FOREIGN KEY ([service_serviceid]) REFERENCES [service] ([serviceid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_contract_statuscontract_statuscontract_statusid] FOREIGN KEY ([statuscontract_statusid]) REFERENCES [statuscontract] ([statusid]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [user] (
        [userid] int NOT NULL IDENTITY,
        [username] nvarchar(50) NOT NULL,
        [username_normalized] nvarchar(50) NOT NULL,
        [names] nvarchar(50) NOT NULL,
        [lastnames] nvarchar(50) NOT NULL,
        [email] varchar(300) NOT NULL,
        [email_hash] varchar(64) NOT NULL,
        [identification] varchar(100) NOT NULL,
        [identification_hash] varchar(64) NOT NULL,
        [password] varchar(100) NOT NULL,
        [rol_rolid] int NOT NULL,
        [userstatus_statusid] varchar(3) NOT NULL,
        [userapproval] int NULL,
        [dateapproval] datetime2 NULL,
        [failed_attempts] int NOT NULL DEFAULT 0,
        [last_login] datetime2 NULL,
        [is_session_active] bit NOT NULL DEFAULT CAST(0 AS bit),
        [reset_token_hash] varchar(64) NULL,
        [reset_token_expires] datetime2 NULL,
        [is_deleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [creationdate] datetime2 NOT NULL,
        [updated_at] datetime2 NULL,
        [usercreate] int NULL,
        [updated_by] int NULL,
        CONSTRAINT [PK_user] PRIMARY KEY ([userid]),
        CONSTRAINT [FK_user_rol_rol_rolid] FOREIGN KEY ([rol_rolid]) REFERENCES [rol] ([rolid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_user_userstatus_userstatus_statusid] FOREIGN KEY ([userstatus_statusid]) REFERENCES [userstatus] ([statusid]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [payments] (
        [paymentid] int NOT NULL IDENTITY,
        [paymentdate] datetime2 NOT NULL,
        [client_clientid] int NOT NULL,
        [contract_contractid] int NOT NULL,
        [amount] decimal(10,2) NOT NULL,
        [is_deleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [created_at] datetime2 NOT NULL,
        [updated_at] datetime2 NULL,
        [created_by] int NULL,
        [updated_by] int NULL,
        CONSTRAINT [PK_payments] PRIMARY KEY ([paymentid]),
        CONSTRAINT [FK_payments_client_client_clientid] FOREIGN KEY ([client_clientid]) REFERENCES [client] ([clientid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_payments_contract_contract_contractid] FOREIGN KEY ([contract_contractid]) REFERENCES [contract] ([contractid]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [cash_session] (
        [cash_session_id] int NOT NULL IDENTITY,
        [cash_cashid] int NOT NULL,
        [user_userid] int NOT NULL,
        [opened_at] datetime2 NOT NULL,
        [closed_at] datetime2 NULL,
        CONSTRAINT [PK_cash_session] PRIMARY KEY ([cash_session_id]),
        CONSTRAINT [FK_cash_session_cash_cash_cashid] FOREIGN KEY ([cash_cashid]) REFERENCES [cash] ([cashid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_cash_session_user_user_userid] FOREIGN KEY ([user_userid]) REFERENCES [user] ([userid]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [turn] (
        [turnid] int NOT NULL IDENTITY,
        [description] char(6) NOT NULL,
        [date] datetime2 NOT NULL,
        [cash_cashid] int NOT NULL,
        [usergestorid] int NOT NULL,
        [attentiontype_attentiontypeid] varchar(3) NOT NULL,
        [status] varchar(3) NOT NULL,
        [attended_by] int NULL,
        [attended_at] datetime2 NULL,
        [is_deleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [created_at] datetime2 NOT NULL,
        [updated_at] datetime2 NULL,
        [created_by] int NULL,
        [updated_by] int NULL,
        CONSTRAINT [PK_turn] PRIMARY KEY ([turnid]),
        CONSTRAINT [FK_turn_attentiontype_attentiontype_attentiontypeid] FOREIGN KEY ([attentiontype_attentiontypeid]) REFERENCES [attentiontype] ([attentiontypeid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_turn_cash_cash_cashid] FOREIGN KEY ([cash_cashid]) REFERENCES [cash] ([cashid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_turn_user_attended_by] FOREIGN KEY ([attended_by]) REFERENCES [user] ([userid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_turn_user_usergestorid] FOREIGN KEY ([usergestorid]) REFERENCES [user] ([userid]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [usercash] (
        [user_userid] int NOT NULL,
        [cash_cashid] int NOT NULL,
        [is_deleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [created_at] datetime2 NOT NULL,
        [updated_at] datetime2 NULL,
        [created_by] int NULL,
        [updated_by] int NULL,
        CONSTRAINT [PK_usercash] PRIMARY KEY ([user_userid], [cash_cashid]),
        CONSTRAINT [FK_usercash_cash_cash_cashid] FOREIGN KEY ([cash_cashid]) REFERENCES [cash] ([cashid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_usercash_user_user_userid] FOREIGN KEY ([user_userid]) REFERENCES [user] ([userid]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE TABLE [attention] (
        [attentionid] int NOT NULL IDENTITY,
        [turn_turnid] int NOT NULL,
        [client_clientid] int NOT NULL,
        [attentiontype_attentiontypeid] varchar(3) NOT NULL,
        [attentionstatus_statusid] int NOT NULL,
        [is_deleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [created_at] datetime2 NOT NULL,
        [updated_at] datetime2 NULL,
        [created_by] int NULL,
        [updated_by] int NULL,
        CONSTRAINT [PK_attention] PRIMARY KEY ([attentionid]),
        CONSTRAINT [FK_attention_attentionstatus_attentionstatus_statusid] FOREIGN KEY ([attentionstatus_statusid]) REFERENCES [attentionstatus] ([statusid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_attention_attentiontype_attentiontype_attentiontypeid] FOREIGN KEY ([attentiontype_attentiontypeid]) REFERENCES [attentiontype] ([attentiontypeid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_attention_client_client_clientid] FOREIGN KEY ([client_clientid]) REFERENCES [client] ([clientid]) ON DELETE NO ACTION,
        CONSTRAINT [FK_attention_turn_turn_turnid] FOREIGN KEY ([turn_turnid]) REFERENCES [turn] ([turnid]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'statusid', N'description') AND [object_id] = OBJECT_ID(N'[attentionstatus]'))
        SET IDENTITY_INSERT [attentionstatus] ON;
    EXEC(N'INSERT INTO [attentionstatus] ([statusid], [description])
    VALUES (1, N''En proceso''),
    (2, N''Finalizada''),
    (3, N''Cancelada'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'statusid', N'description') AND [object_id] = OBJECT_ID(N'[attentionstatus]'))
        SET IDENTITY_INSERT [attentionstatus] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'attentiontypeid', N'description') AND [object_id] = OBJECT_ID(N'[attentiontype]'))
        SET IDENTITY_INSERT [attentiontype] ON;
    EXEC(N'INSERT INTO [attentiontype] ([attentiontypeid], [description])
    VALUES (''AC'', N''Atención al cliente''),
    (''CC'', N''Cancelación de contrato''),
    (''CF'', N''Cambio de forma de pago''),
    (''CS'', N''Cambio de servicio''),
    (''PS'', N''Pago de servicio'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'attentiontypeid', N'description') AND [object_id] = OBJECT_ID(N'[attentiontype]'))
        SET IDENTITY_INSERT [attentiontype] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'cashid', N'active', N'created_at', N'created_by', N'cashdescription', N'updated_at', N'updated_by') AND [object_id] = OBJECT_ID(N'[cash]'))
        SET IDENTITY_INSERT [cash] ON;
    EXEC(N'INSERT INTO [cash] ([cashid], [active], [created_at], [created_by], [cashdescription], [updated_at], [updated_by])
    VALUES (1, CAST(1 AS bit), ''2026-01-01T00:00:00.0000000Z'', NULL, N''Caja 1'', NULL, NULL),
    (2, CAST(1 AS bit), ''2026-01-01T00:00:00.0000000Z'', NULL, N''Caja 2'', NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'cashid', N'active', N'created_at', N'created_by', N'cashdescription', N'updated_at', N'updated_by') AND [object_id] = OBJECT_ID(N'[cash]'))
        SET IDENTITY_INSERT [cash] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'menuid', N'icon', N'label', N'order', N'parent_id', N'route') AND [object_id] = OBJECT_ID(N'[menu]'))
        SET IDENTITY_INSERT [menu] ON;
    EXEC(N'INSERT INTO [menu] ([menuid], [icon], [label], [order], [parent_id], [route])
    VALUES (1, ''pi pi-home'', N''Inicio'', 1, NULL, ''/home''),
    (2, ''pi pi-chart-bar'', N''Dashboard'', 2, NULL, ''/dashboard''),
    (3, ''pi pi-users'', N''Usuarios'', 3, NULL, ''/users''),
    (4, ''pi pi-briefcase'', N''Cajas'', 4, NULL, ''/cashes''),
    (5, ''pi pi-ticket'', N''Turnos'', 5, NULL, ''/turns''),
    (6, ''pi pi-wallet'', N''Procesos de caja'', 6, NULL, ''/cashier''),
    (7, ''pi pi-id-card'', N''Clientes'', 7, NULL, ''/clients''),
    (8, ''pi pi-wifi'', N''Servicios'', 8, NULL, ''/services'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'menuid', N'icon', N'label', N'order', N'parent_id', N'route') AND [object_id] = OBJECT_ID(N'[menu]'))
        SET IDENTITY_INSERT [menu] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'methodpaymentid', N'description') AND [object_id] = OBJECT_ID(N'[methodpayment]'))
        SET IDENTITY_INSERT [methodpayment] ON;
    EXEC(N'INSERT INTO [methodpayment] ([methodpaymentid], [description])
    VALUES (1, N''Efectivo''),
    (2, N''Tarjeta de crédito''),
    (3, N''Tarjeta de débito''),
    (4, N''Transferencia bancaria''),
    (5, N''Débito automático'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'methodpaymentid', N'description') AND [object_id] = OBJECT_ID(N'[methodpayment]'))
        SET IDENTITY_INSERT [methodpayment] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'rolid', N'rolname') AND [object_id] = OBJECT_ID(N'[rol]'))
        SET IDENTITY_INSERT [rol] ON;
    EXEC(N'INSERT INTO [rol] ([rolid], [rolname])
    VALUES (1, ''ADMIN''),
    (2, ''GESTOR''),
    (3, ''CAJERO''),
    (4, ''CLIENTE'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'rolid', N'rolname') AND [object_id] = OBJECT_ID(N'[rol]'))
        SET IDENTITY_INSERT [rol] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'serviceid', N'created_at', N'created_by', N'servicedescription', N'servicename', N'price', N'speed_mbps', N'updated_at', N'updated_by') AND [object_id] = OBJECT_ID(N'[service]'))
        SET IDENTITY_INSERT [service] ON;
    EXEC(N'INSERT INTO [service] ([serviceid], [created_at], [created_by], [servicedescription], [servicename], [price], [speed_mbps], [updated_at], [updated_by])
    VALUES (1, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Internet de fibra óptica para uso básico: navegación, correo y redes sociales.'', N''Plan Básico'', 20.0, 100, NULL, NULL),
    (2, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Internet de fibra óptica para el hogar: streaming HD y teletrabajo.'', N''Plan Hogar'', 30.0, 300, NULL, NULL),
    (3, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Internet de fibra óptica de alto rendimiento: gaming, 4K y múltiples dispositivos.'', N''Plan Pro'', 45.0, 600, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'serviceid', N'created_at', N'created_by', N'servicedescription', N'servicename', N'price', N'speed_mbps', N'updated_at', N'updated_by') AND [object_id] = OBJECT_ID(N'[service]'))
        SET IDENTITY_INSERT [service] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'statusid', N'description') AND [object_id] = OBJECT_ID(N'[statuscontract]'))
        SET IDENTITY_INSERT [statuscontract] ON;
    EXEC(N'INSERT INTO [statuscontract] ([statusid], [description])
    VALUES (''CAN'', N''Contrato cancelado''),
    (''REN'', N''Renovación de servicio''),
    (''SUS'', N''Contrato sustituido''),
    (''VIG'', N''Contrato vigente'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'statusid', N'description') AND [object_id] = OBJECT_ID(N'[statuscontract]'))
        SET IDENTITY_INSERT [statuscontract] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'statusid', N'description') AND [object_id] = OBJECT_ID(N'[userstatus]'))
        SET IDENTITY_INSERT [userstatus] ON;
    EXEC(N'INSERT INTO [userstatus] ([statusid], [description])
    VALUES (''ACT'', N''Activo''),
    (''BLO'', N''Bloqueado''),
    (''INA'', N''Inactivo''),
    (''PEN'', N''Pendiente de aprobación'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'statusid', N'description') AND [object_id] = OBJECT_ID(N'[userstatus]'))
        SET IDENTITY_INSERT [userstatus] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'deviceid', N'created_at', N'created_by', N'devicename', N'service_serviceid', N'updated_at', N'updated_by') AND [object_id] = OBJECT_ID(N'[device]'))
        SET IDENTITY_INSERT [device] ON;
    EXEC(N'INSERT INTO [device] ([deviceid], [created_at], [created_by], [devicename], [service_serviceid], [updated_at], [updated_by])
    VALUES (1, ''2026-01-01T00:00:00.0000000Z'', NULL, N''ONT fibra óptica'', 1, NULL, NULL),
    (2, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Router WiFi 5'', 1, NULL, NULL),
    (3, ''2026-01-01T00:00:00.0000000Z'', NULL, N''ONT fibra óptica'', 2, NULL, NULL),
    (4, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Router WiFi 6'', 2, NULL, NULL),
    (5, ''2026-01-01T00:00:00.0000000Z'', NULL, N''ONT fibra óptica'', 3, NULL, NULL),
    (6, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Router WiFi 6 Mesh'', 3, NULL, NULL),
    (7, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Repetidor Mesh'', 3, NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'deviceid', N'created_at', N'created_by', N'devicename', N'service_serviceid', N'updated_at', N'updated_by') AND [object_id] = OBJECT_ID(N'[device]'))
        SET IDENTITY_INSERT [device] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'menu_menuid', N'rol_rolid') AND [object_id] = OBJECT_ID(N'[rol_menu]'))
        SET IDENTITY_INSERT [rol_menu] ON;
    EXEC(N'INSERT INTO [rol_menu] ([menu_menuid], [rol_rolid])
    VALUES (1, 1),
    (2, 1),
    (3, 1),
    (4, 1),
    (8, 1),
    (1, 2),
    (3, 2),
    (4, 2),
    (5, 2),
    (1, 3),
    (6, 3),
    (7, 3)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'menu_menuid', N'rol_rolid') AND [object_id] = OBJECT_ID(N'[rol_menu]'))
        SET IDENTITY_INSERT [rol_menu] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_attention_attentionstatus_statusid] ON [attention] ([attentionstatus_statusid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_attention_attentiontype_attentiontypeid] ON [attention] ([attentiontype_attentiontypeid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_attention_client_clientid] ON [attention] ([client_clientid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_attention_turn_turnid] ON [attention] ([turn_turnid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_cash_session_open_cash] ON [cash_session] ([cash_cashid]) WHERE [closed_at] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_cash_session_open_user] ON [cash_session] ([user_userid]) WHERE [closed_at] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_client_identification] ON [client] ([identification]) WHERE [is_deleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_contract_client_clientid_statuscontract_statusid] ON [contract] ([client_clientid], [statuscontract_statusid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_contract_methodpayment_methodpaymentid] ON [contract] ([methodpayment_methodpaymentid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_contract_service_serviceid] ON [contract] ([service_serviceid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_contract_statuscontract_statusid] ON [contract] ([statuscontract_statusid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_device_service_serviceid] ON [device] ([service_serviceid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_menu_parent_id] ON [menu] ([parent_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_payments_client_clientid] ON [payments] ([client_clientid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_payments_contract_contractid] ON [payments] ([contract_contractid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_rol_rolname] ON [rol] ([rolname]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_rol_menu_menu_menuid] ON [rol_menu] ([menu_menuid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_turn_attended_by] ON [turn] ([attended_by]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_turn_attentiontype_attentiontypeid] ON [turn] ([attentiontype_attentiontypeid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_turn_cash_cashid_status] ON [turn] ([cash_cashid], [status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_turn_date] ON [turn] ([date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_turn_usergestorid] ON [turn] ([usergestorid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_user_email_hash] ON [user] ([email_hash]) WHERE [is_deleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_user_identification_hash] ON [user] ([identification_hash]) WHERE [is_deleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_user_rol_rolid] ON [user] ([rol_rolid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_user_username_normalized] ON [user] ([username_normalized]) WHERE [is_deleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_user_userstatus_statusid] ON [user] ([userstatus_statusid]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_usercash_cash_cashid] ON [usercash] ([cash_cashid]);
END;
GO

-- -----------------------------------------------------------------------------
-- Stored procedures y funciones (CREATE OR ALTER: idempotentes)
-- -----------------------------------------------------------------------------
-- =============================================================================
-- sp_generate_turn_code
-- Genera el código de turno XX9999: prefijo = tipo de atención (AC, PS, CS, CF, CC)
-- + secuencia de 4 dígitos por tipo y por día (hora de Ecuador, UTC-5).
-- Atómico: el contador vive en dbo.turn_sequence y se incrementa con UPDLOCK/HOLDLOCK
-- dentro de una transacción, por lo que dos llamadas concurrentes nunca obtienen el mismo número.
--
-- Uso:
--   DECLARE @code VARCHAR(6);
--   EXEC dbo.sp_generate_turn_code @attentiontypeid = 'AC', @code = @code OUTPUT;
--   SELECT @code;  -- AC0001
-- =============================================================================
CREATE OR ALTER PROCEDURE dbo.sp_generate_turn_code
    @attentiontypeid VARCHAR(3),
    @code VARCHAR(6) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.attentiontype WHERE attentiontypeid = @attentiontypeid)
        THROW 50001, N'El tipo de atención no existe.', 1;

    IF @attentiontypeid NOT LIKE '[A-Z][A-Z]'
        THROW 50002, N'El tipo de atención debe tener 2 letras mayúsculas.', 1;

    DECLARE @today DATE = CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time' AS DATE);
    DECLARE @next INT;

    BEGIN TRANSACTION;

        UPDATE dbo.turn_sequence WITH (UPDLOCK, HOLDLOCK)
           SET @next = last_value = last_value + 1
         WHERE attentiontypeid = @attentiontypeid
           AND seq_date = @today;

        IF @@ROWCOUNT = 0
        BEGIN
            SET @next = 1;
            INSERT INTO dbo.turn_sequence (attentiontypeid, seq_date, last_value)
            VALUES (@attentiontypeid, @today, 1);
        END

        IF @next > 9999
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50003, N'Se alcanzó el máximo de 9999 turnos diarios para este tipo de atención.', 1;
        END

    COMMIT TRANSACTION;

    SET @code = @attentiontypeid + RIGHT('0000' + CAST(@next AS VARCHAR(4)), 4);
END
GO

-- =============================================================================
-- fn_turns_attended_today
-- Total de turnos atendidos HOY (hora de Ecuador) según el rol del usuario:
--   CAJERO -> turnos que él atendió
--   GESTOR -> turnos que él asignó a cajas/cajeros y ya fueron atendidos
--   ADMIN  -> total de turnos atendidos
-- Uso: SELECT dbo.fn_turns_attended_today(3, 'CAJERO');
-- =============================================================================
CREATE OR ALTER FUNCTION dbo.fn_turns_attended_today
(
    @userid INT,
    @role   VARCHAR(20)
)
RETURNS INT
AS
BEGIN
    DECLARE @today DATE = CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time' AS DATE);
    -- Límites del día local expresados en UTC (las fechas se guardan en UTC).
    DECLARE @fromUtc DATETIME2 = CAST(CAST(@today AS DATETIME2) AT TIME ZONE 'SA Pacific Standard Time' AT TIME ZONE 'UTC' AS DATETIME2);
    DECLARE @toUtc   DATETIME2 = DATEADD(DAY, 1, @fromUtc);
    DECLARE @total INT;

    SELECT @total = COUNT(*)
      FROM dbo.turn t
     WHERE t.is_deleted = 0
       AND t.status = 'ATE'
       AND t.attended_at >= @fromUtc
       AND t.attended_at <  @toUtc
       AND (
             (@role = 'CAJERO' AND t.attended_by  = @userid)
          OR (@role = 'GESTOR' AND t.usergestorid = @userid)
          OR (@role = 'ADMIN')
           );

    RETURN ISNULL(@total, 0);
END
GO

-- =============================================================================
-- sp_dashboard_indicators
-- Indicadores del dashboard del administrador en un único result set
-- (category, indicator, value) para consumirlo fácilmente desde EF / el frontend.
--   USUARIOS  : estado actual (activos, inactivos, bloqueados, pendientes, sesión activa/inactiva)
--   ROLES     : usuarios por rol
--   CAJAS     : estado actual de cajas (activas, inactivas, en operación, sin cajero)
--   PERIODO   : actividad entre @from y @to (fechas locales, inclusivas)
--   CAJA      : turnos atendidos por caja en el periodo
--   CAJERO    : turnos atendidos por cajero en el periodo
--   GESTOR    : turnos asignados por gestor en el periodo
-- Uso: EXEC dbo.sp_dashboard_indicators @from = '2026-12-01', @to = '2026-12-31';
-- =============================================================================
CREATE OR ALTER PROCEDURE dbo.sp_dashboard_indicators
    @from DATE = NULL,
    @to   DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @today DATE = CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time' AS DATE);
    SET @from = ISNULL(@from, @today);
    SET @to   = ISNULL(@to, @today);
    IF @to < @from
        THROW 50010, N'La fecha hasta debe ser mayor o igual a la fecha desde.', 1;

    DECLARE @fromUtc DATETIME2 = CAST(CAST(@from AS DATETIME2) AT TIME ZONE 'SA Pacific Standard Time' AT TIME ZONE 'UTC' AS DATETIME2);
    DECLARE @toUtc   DATETIME2 = CAST(CAST(DATEADD(DAY, 1, @to) AS DATETIME2) AT TIME ZONE 'SA Pacific Standard Time' AT TIME ZONE 'UTC' AS DATETIME2);

    DECLARE @result TABLE (category VARCHAR(20), indicator NVARCHAR(100), value DECIMAL(18, 2), sort INT IDENTITY(1, 1));

    -- USUARIOS (estado actual, sin contar eliminados)
    INSERT INTO @result (category, indicator, value)
    SELECT 'USUARIOS', N'Total', COUNT(*) FROM dbo.[user] WHERE is_deleted = 0
    UNION ALL SELECT 'USUARIOS', N'Activos',     COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND userstatus_statusid = 'ACT'
    UNION ALL SELECT 'USUARIOS', N'Inactivos',   COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND userstatus_statusid = 'INA'
    UNION ALL SELECT 'USUARIOS', N'Bloqueados',  COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND userstatus_statusid = 'BLO'
    UNION ALL SELECT 'USUARIOS', N'Pendientes de aprobación', COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND userstatus_statusid = 'PEN'
    UNION ALL SELECT 'USUARIOS', N'Con sesión activa', COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND is_session_active = 1
    UNION ALL SELECT 'USUARIOS', N'Sin sesión activa', COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND is_session_active = 0
    UNION ALL SELECT 'USUARIOS', N'Creados en el periodo', COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND creationdate >= @fromUtc AND creationdate < @toUtc;

    -- ROLES
    INSERT INTO @result (category, indicator, value)
    SELECT 'ROLES', r.rolname, COUNT(u.userid)
      FROM dbo.rol r
      LEFT JOIN dbo.[user] u ON u.rol_rolid = r.rolid AND u.is_deleted = 0
     WHERE r.rolname <> 'CLIENTE'
     GROUP BY r.rolid, r.rolname
     ORDER BY r.rolid;

    -- CAJAS (estado actual)
    INSERT INTO @result (category, indicator, value)
    SELECT 'CAJAS', N'Total', COUNT(*) FROM dbo.cash WHERE is_deleted = 0
    UNION ALL SELECT 'CAJAS', N'Activas',   COUNT(*) FROM dbo.cash WHERE is_deleted = 0 AND active = 1
    UNION ALL SELECT 'CAJAS', N'Inactivas', COUNT(*) FROM dbo.cash WHERE is_deleted = 0 AND active = 0
    UNION ALL SELECT 'CAJAS', N'En operación', COUNT(*) FROM dbo.cash_session s JOIN dbo.cash c ON c.cashid = s.cash_cashid AND c.is_deleted = 0 WHERE s.closed_at IS NULL
    UNION ALL SELECT 'CAJAS', N'Sin cajero asignado', COUNT(*) FROM dbo.cash c
              WHERE c.is_deleted = 0 AND NOT EXISTS (SELECT 1 FROM dbo.usercash uc WHERE uc.cash_cashid = c.cashid AND uc.is_deleted = 0);

    -- PERIODO
    INSERT INTO @result (category, indicator, value)
    SELECT 'PERIODO', N'Turnos asignados',  COUNT(*) FROM dbo.turn WHERE is_deleted = 0 AND [date] >= @fromUtc AND [date] < @toUtc
    UNION ALL SELECT 'PERIODO', N'Turnos atendidos', COUNT(*) FROM dbo.turn WHERE is_deleted = 0 AND status = 'ATE' AND attended_at >= @fromUtc AND attended_at < @toUtc
    UNION ALL SELECT 'PERIODO', N'Turnos pendientes', COUNT(*) FROM dbo.turn WHERE is_deleted = 0 AND status IN ('PEN', 'LLA') AND [date] >= @fromUtc AND [date] < @toUtc
    -- Un contrato REN puede cancelarse luego (pasa a CAN), así que el estado actual no sirve para saber su origen.
    -- SUS es un estado final y cada cambio de servicio genera exactamente uno: el contrato sustituido se actualiza
    -- a SUS en el mismo guardado en que se crea el REN. Por eso:
    --   cambios de servicio = contratos SUS actualizados en el periodo
    --   contratos nuevos    = contratos creados en el periodo - renovaciones creadas en el periodo (= cambios)
    UNION ALL SELECT 'PERIODO', N'Contratos nuevos',
              (SELECT COUNT(*) FROM dbo.contract WHERE is_deleted = 0 AND created_at >= @fromUtc AND created_at < @toUtc)
            - (SELECT COUNT(*) FROM dbo.contract WHERE is_deleted = 0 AND statuscontract_statusid = 'SUS' AND updated_at >= @fromUtc AND updated_at < @toUtc)
    UNION ALL SELECT 'PERIODO', N'Cambios de servicio', COUNT(*) FROM dbo.contract WHERE is_deleted = 0 AND statuscontract_statusid = 'SUS' AND updated_at >= @fromUtc AND updated_at < @toUtc
    UNION ALL SELECT 'PERIODO', N'Contratos cancelados', COUNT(*) FROM dbo.contract WHERE is_deleted = 0 AND statuscontract_statusid = 'CAN' AND enddate >= @fromUtc AND enddate < @toUtc
    UNION ALL SELECT 'PERIODO', N'Pagos registrados', COUNT(*) FROM dbo.payments WHERE is_deleted = 0 AND paymentdate >= @fromUtc AND paymentdate < @toUtc
    UNION ALL SELECT 'PERIODO', N'Monto recaudado', ISNULL(SUM(amount), 0) FROM dbo.payments WHERE is_deleted = 0 AND paymentdate >= @fromUtc AND paymentdate < @toUtc;

    -- CAJA: turnos atendidos por caja
    INSERT INTO @result (category, indicator, value)
    SELECT 'CAJA', c.cashdescription,
           (SELECT COUNT(*) FROM dbo.turn t
             WHERE t.cash_cashid = c.cashid AND t.is_deleted = 0 AND t.status = 'ATE'
               AND t.attended_at >= @fromUtc AND t.attended_at < @toUtc)
      FROM dbo.cash c
     WHERE c.is_deleted = 0
     ORDER BY c.cashid;

    -- CAJERO: turnos atendidos por cajero
    INSERT INTO @result (category, indicator, value)
    SELECT 'CAJERO', u.username,
           (SELECT COUNT(*) FROM dbo.turn t
             WHERE t.attended_by = u.userid AND t.is_deleted = 0 AND t.status = 'ATE'
               AND t.attended_at >= @fromUtc AND t.attended_at < @toUtc)
      FROM dbo.[user] u
      JOIN dbo.rol r ON r.rolid = u.rol_rolid AND r.rolname = 'CAJERO'
     WHERE u.is_deleted = 0
     ORDER BY u.username;

    -- GESTOR: turnos asignados por gestor
    INSERT INTO @result (category, indicator, value)
    SELECT 'GESTOR', u.username,
           (SELECT COUNT(*) FROM dbo.turn t
             WHERE t.usergestorid = u.userid AND t.is_deleted = 0
               AND t.[date] >= @fromUtc AND t.[date] < @toUtc)
      FROM dbo.[user] u
      JOIN dbo.rol r ON r.rolid = u.rol_rolid AND r.rolname = 'GESTOR'
     WHERE u.is_deleted = 0
     ORDER BY u.username;

    SELECT category, indicator, value FROM @result ORDER BY sort;
END
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204162102_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204162102_InitialCreate', N'10.0.15');
END;

COMMIT;
GO

-- =============================================================================
-- Seed de usuarios iniciales (equivale a UserSeeder.SeedUsersAsync de la API)
-- Contraseña de los 4 usuarios: Admin1234 (hash BCrypt, factor 11).
-- Correo e identificación van cifrados con AES-256-GCM y sus *_hash con HMAC-SHA256
-- usando las claves DE DESARROLLO de .env.example (ENCRYPTION_KEY / ENCRYPTION_HMAC_KEY).
-- Con otras claves estos valores no se pueden descifrar: en ese caso no ejecute esta
-- sección y deje que la API cree los usuarios al arrancar (Seed__Enabled=true).
-- Idempotente: solo inserta los usuarios y asignaciones que no existen.
-- =============================================================================
SET NOCOUNT ON;
GO

DECLARE @now DATETIME2 = SYSUTCDATETIME();
DECLARE @password VARCHAR(100) = '$2a$11$r3OVXFRXJFaLqd2jpCil1e/bvexV3WK.Yy4Qx8zO705atvGB7nGwS';

DECLARE @seed TABLE (
    username NVARCHAR(100), names NVARCHAR(100), lastnames NVARCHAR(100),
    email VARCHAR(300), email_hash VARCHAR(64),
    identification VARCHAR(100), identification_hash VARCHAR(64),
    rolid INT, cashid INT NULL);

INSERT INTO @seed VALUES
 (N'admin001', N'Administrador', N'General',
  'DPT0hFl23yAztmW065VwtlL2tZsFKA4cSMOoEiJFPaqb0BbQoQSVkGUg29g0/uR9Yuc=', 'e9b23b0654cf0b971e5292663324694387310dc3d0529ce93bc05378a9a967e4',
  'QJJaFq+QI0BEIom8OhqpvSK9snZDkyMOX1RhGxVtP3qvrXBR8Cs=', '37c808328a1d286938de02e4b095a86e3205dd9da98134e6a9df834752dda25c', 1, NULL),
 (N'gestor01', N'Gabriela', N'Gestora',
  'H3LqsyjZkz0EHQUq0himOK760jicAvIEdQSJspJm7w8b0Lrhg1rZ8OjPHchWmUn/NZI=', 'e8e18c2f18a9600ea0eef459fe2cccef5593465b7d7a39f49f8fc58791e58efc',
  '0GgUXXkc/tbevJ/i6P31mQQESK8RytDYjFnqc1fWgLPTFzKHaB4=', '475f80d35c7eba1de6a1084aa7e65afab09ce540e04449f8878bc9f87058b066', 2, NULL),
 (N'cajero01', N'Carlos', N'Cajero',
  '2nN+5ilBxpz1SL3AI/0NFdGmJXJ5fnIzClGD188Q+CMLsL6Mp+vBmlWN19MuBtIPZb8=', '497252cb0c294167eabe8ad17e4c81080b18fde364e4b2f7cec0cc6bf0893c24',
  't5WFaRkRfdwOiLzo0NMoTRP54D/fSJBGNq+e7xUdVcwE0ucUmQM=', '6451f5c5794a5a4292c5cbff90f89b7510af0a78d755cd8084bf939ca16f0b47', 3, 1),
 (N'cajero02', N'Camila', N'Cajera',
  '1L2M+AJr2ZvhW4CJs/Z6LEequ1Z3IUxPARpukR4Ydz74nzS7tZN5qFNjCK9ZYakt0/w=', 'e08762f1751d85e1eef78f62fd78af54e14c84ff81c09c06964494db89dd4ca3',
  'nfWmJkItwZW3NzvfBeUi1VOFp24hPoGBgO4aU9sUh/i1AMMqDYQ=', 'b74ec45d62508c2cf20da3f1dc7b24c61ff0925652a14d0b37e05f736685a67c', 3, 2);

INSERT INTO dbo.[user] (username, username_normalized, names, lastnames, email, email_hash,
    identification, identification_hash, password, rol_rolid, userstatus_statusid,
    dateapproval, failed_attempts, is_session_active, is_deleted, creationdate)
SELECT s.username, UPPER(s.username), s.names, s.lastnames, s.email, s.email_hash,
    s.identification, s.identification_hash, @password, s.rolid, 'ACT',
    @now, 0, 0, 0, @now
FROM @seed s
WHERE NOT EXISTS (SELECT 1 FROM dbo.[user] u WHERE u.username_normalized = UPPER(s.username));

-- Cajeros asignados a su caja (Caja 1 y Caja 2 vienen del seed de la migración).
INSERT INTO dbo.usercash (user_userid, cash_cashid, is_deleted, created_at)
SELECT u.userid, s.cashid, 0, @now
FROM @seed s
JOIN dbo.[user] u ON u.username_normalized = UPPER(s.username)
WHERE s.cashid IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.usercash uc WHERE uc.user_userid = u.userid AND uc.cash_cashid = s.cashid);
GO
