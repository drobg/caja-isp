using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CajaIsp.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "attentionstatus",
                columns: table => new
                {
                    statusid = table.Column<int>(type: "int", nullable: false),
                    description = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attentionstatus", x => x.statusid);
                });

            migrationBuilder.CreateTable(
                name: "attentiontype",
                columns: table => new
                {
                    attentiontypeid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attentiontype", x => x.attentiontypeid);
                });

            migrationBuilder.CreateTable(
                name: "cash",
                columns: table => new
                {
                    cashid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    cashdescription = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    active = table.Column<bool>(type: "bit", nullable: false),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    updated_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cash", x => x.cashid);
                });

            migrationBuilder.CreateTable(
                name: "client",
                columns: table => new
                {
                    clientid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    lastname = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    identification = table.Column<string>(type: "varchar(13)", unicode: false, maxLength: 13, nullable: false),
                    email = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    phonenumber = table.Column<string>(type: "varchar(13)", unicode: false, maxLength: 13, nullable: false),
                    address = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    referenceaddress = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    updated_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_client", x => x.clientid);
                });

            migrationBuilder.CreateTable(
                name: "menu",
                columns: table => new
                {
                    menuid = table.Column<int>(type: "int", nullable: false),
                    label = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    icon = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    route = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    parent_id = table.Column<int>(type: "int", nullable: true),
                    order = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_menu", x => x.menuid);
                    table.ForeignKey(
                        name: "FK_menu_menu_parent_id",
                        column: x => x.parent_id,
                        principalTable: "menu",
                        principalColumn: "menuid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "methodpayment",
                columns: table => new
                {
                    methodpaymentid = table.Column<int>(type: "int", nullable: false),
                    description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_methodpayment", x => x.methodpaymentid);
                });

            migrationBuilder.CreateTable(
                name: "rol",
                columns: table => new
                {
                    rolid = table.Column<int>(type: "int", nullable: false),
                    rolname = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rol", x => x.rolid);
                });

            migrationBuilder.CreateTable(
                name: "service",
                columns: table => new
                {
                    serviceid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    servicename = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    servicedescription = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    speed_mbps = table.Column<int>(type: "int", nullable: false),
                    price = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    updated_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service", x => x.serviceid);
                });

            migrationBuilder.CreateTable(
                name: "statuscontract",
                columns: table => new
                {
                    statusid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_statuscontract", x => x.statusid);
                });

            migrationBuilder.CreateTable(
                name: "userstatus",
                columns: table => new
                {
                    statusid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    description = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_userstatus", x => x.statusid);
                });

            migrationBuilder.CreateTable(
                name: "turn_sequence",
                columns: table => new
                {
                    attentiontypeid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    seq_date = table.Column<DateOnly>(type: "date", nullable: false),
                    last_value = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_turn_sequence", x => new { x.attentiontypeid, x.seq_date });
                    table.ForeignKey(
                        name: "FK_turn_sequence_attentiontype_attentiontypeid",
                        column: x => x.attentiontypeid,
                        principalTable: "attentiontype",
                        principalColumn: "attentiontypeid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rol_menu",
                columns: table => new
                {
                    rol_rolid = table.Column<int>(type: "int", nullable: false),
                    menu_menuid = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rol_menu", x => new { x.rol_rolid, x.menu_menuid });
                    table.ForeignKey(
                        name: "FK_rol_menu_menu_menu_menuid",
                        column: x => x.menu_menuid,
                        principalTable: "menu",
                        principalColumn: "menuid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rol_menu_rol_rol_rolid",
                        column: x => x.rol_rolid,
                        principalTable: "rol",
                        principalColumn: "rolid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "device",
                columns: table => new
                {
                    deviceid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    devicename = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    service_serviceid = table.Column<int>(type: "int", nullable: false),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    updated_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_device", x => x.deviceid);
                    table.ForeignKey(
                        name: "FK_device_service_service_serviceid",
                        column: x => x.service_serviceid,
                        principalTable: "service",
                        principalColumn: "serviceid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "contract",
                columns: table => new
                {
                    contractid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    startdate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    enddate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    service_serviceid = table.Column<int>(type: "int", nullable: false),
                    statuscontract_statusid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    client_clientid = table.Column<int>(type: "int", nullable: false),
                    methodpayment_methodpaymentid = table.Column<int>(type: "int", nullable: false),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    updated_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contract", x => x.contractid);
                    table.ForeignKey(
                        name: "FK_contract_client_client_clientid",
                        column: x => x.client_clientid,
                        principalTable: "client",
                        principalColumn: "clientid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contract_methodpayment_methodpayment_methodpaymentid",
                        column: x => x.methodpayment_methodpaymentid,
                        principalTable: "methodpayment",
                        principalColumn: "methodpaymentid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contract_service_service_serviceid",
                        column: x => x.service_serviceid,
                        principalTable: "service",
                        principalColumn: "serviceid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contract_statuscontract_statuscontract_statusid",
                        column: x => x.statuscontract_statusid,
                        principalTable: "statuscontract",
                        principalColumn: "statusid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user",
                columns: table => new
                {
                    userid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    username = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    username_normalized = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    names = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    lastnames = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    email = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: false),
                    email_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    identification = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    identification_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    password = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    rol_rolid = table.Column<int>(type: "int", nullable: false),
                    userstatus_statusid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    userapproval = table.Column<int>(type: "int", nullable: true),
                    dateapproval = table.Column<DateTime>(type: "datetime2", nullable: true),
                    failed_attempts = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    last_login = table.Column<DateTime>(type: "datetime2", nullable: true),
                    is_session_active = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    reset_token_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    reset_token_expires = table.Column<DateTime>(type: "datetime2", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    creationdate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    usercreate = table.Column<int>(type: "int", nullable: true),
                    updated_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user", x => x.userid);
                    table.ForeignKey(
                        name: "FK_user_rol_rol_rolid",
                        column: x => x.rol_rolid,
                        principalTable: "rol",
                        principalColumn: "rolid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_userstatus_userstatus_statusid",
                        column: x => x.userstatus_statusid,
                        principalTable: "userstatus",
                        principalColumn: "statusid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    paymentid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    paymentdate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    client_clientid = table.Column<int>(type: "int", nullable: false),
                    contract_contractid = table.Column<int>(type: "int", nullable: false),
                    amount = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    updated_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payments", x => x.paymentid);
                    table.ForeignKey(
                        name: "FK_payments_client_client_clientid",
                        column: x => x.client_clientid,
                        principalTable: "client",
                        principalColumn: "clientid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payments_contract_contract_contractid",
                        column: x => x.contract_contractid,
                        principalTable: "contract",
                        principalColumn: "contractid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cash_session",
                columns: table => new
                {
                    cash_session_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    cash_cashid = table.Column<int>(type: "int", nullable: false),
                    user_userid = table.Column<int>(type: "int", nullable: false),
                    opened_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    closed_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cash_session", x => x.cash_session_id);
                    table.ForeignKey(
                        name: "FK_cash_session_cash_cash_cashid",
                        column: x => x.cash_cashid,
                        principalTable: "cash",
                        principalColumn: "cashid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cash_session_user_user_userid",
                        column: x => x.user_userid,
                        principalTable: "user",
                        principalColumn: "userid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "turn",
                columns: table => new
                {
                    turnid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    description = table.Column<string>(type: "char(6)", unicode: false, fixedLength: true, maxLength: 6, nullable: false),
                    date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    cash_cashid = table.Column<int>(type: "int", nullable: false),
                    usergestorid = table.Column<int>(type: "int", nullable: false),
                    attentiontype_attentiontypeid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    status = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    attended_by = table.Column<int>(type: "int", nullable: true),
                    attended_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    updated_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_turn", x => x.turnid);
                    table.ForeignKey(
                        name: "FK_turn_attentiontype_attentiontype_attentiontypeid",
                        column: x => x.attentiontype_attentiontypeid,
                        principalTable: "attentiontype",
                        principalColumn: "attentiontypeid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_turn_cash_cash_cashid",
                        column: x => x.cash_cashid,
                        principalTable: "cash",
                        principalColumn: "cashid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_turn_user_attended_by",
                        column: x => x.attended_by,
                        principalTable: "user",
                        principalColumn: "userid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_turn_user_usergestorid",
                        column: x => x.usergestorid,
                        principalTable: "user",
                        principalColumn: "userid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "usercash",
                columns: table => new
                {
                    user_userid = table.Column<int>(type: "int", nullable: false),
                    cash_cashid = table.Column<int>(type: "int", nullable: false),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    updated_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usercash", x => new { x.user_userid, x.cash_cashid });
                    table.ForeignKey(
                        name: "FK_usercash_cash_cash_cashid",
                        column: x => x.cash_cashid,
                        principalTable: "cash",
                        principalColumn: "cashid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_usercash_user_user_userid",
                        column: x => x.user_userid,
                        principalTable: "user",
                        principalColumn: "userid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "attention",
                columns: table => new
                {
                    attentionid = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    turn_turnid = table.Column<int>(type: "int", nullable: false),
                    client_clientid = table.Column<int>(type: "int", nullable: false),
                    attentiontype_attentiontypeid = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    attentionstatus_statusid = table.Column<int>(type: "int", nullable: false),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    updated_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attention", x => x.attentionid);
                    table.ForeignKey(
                        name: "FK_attention_attentionstatus_attentionstatus_statusid",
                        column: x => x.attentionstatus_statusid,
                        principalTable: "attentionstatus",
                        principalColumn: "statusid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_attention_attentiontype_attentiontype_attentiontypeid",
                        column: x => x.attentiontype_attentiontypeid,
                        principalTable: "attentiontype",
                        principalColumn: "attentiontypeid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_attention_client_client_clientid",
                        column: x => x.client_clientid,
                        principalTable: "client",
                        principalColumn: "clientid",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_attention_turn_turn_turnid",
                        column: x => x.turn_turnid,
                        principalTable: "turn",
                        principalColumn: "turnid",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "attentionstatus",
                columns: new[] { "statusid", "description" },
                values: new object[,]
                {
                    { 1, "En proceso" },
                    { 2, "Finalizada" },
                    { 3, "Cancelada" }
                });

            migrationBuilder.InsertData(
                table: "attentiontype",
                columns: new[] { "attentiontypeid", "description" },
                values: new object[,]
                {
                    { "AC", "Atención al cliente" },
                    { "CC", "Cancelación de contrato" },
                    { "CF", "Cambio de forma de pago" },
                    { "CS", "Cambio de servicio" },
                    { "PS", "Pago de servicio" }
                });

            migrationBuilder.InsertData(
                table: "cash",
                columns: new[] { "cashid", "active", "created_at", "created_by", "cashdescription", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Caja 1", null, null },
                    { 2, true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Caja 2", null, null }
                });

            migrationBuilder.InsertData(
                table: "menu",
                columns: new[] { "menuid", "icon", "label", "order", "parent_id", "route" },
                values: new object[,]
                {
                    { 1, "pi pi-home", "Inicio", 1, null, "/home" },
                    { 2, "pi pi-chart-bar", "Dashboard", 2, null, "/dashboard" },
                    { 3, "pi pi-users", "Usuarios", 3, null, "/users" },
                    { 4, "pi pi-briefcase", "Cajas", 4, null, "/cashes" },
                    { 5, "pi pi-ticket", "Turnos", 5, null, "/turns" },
                    { 6, "pi pi-wallet", "Procesos de caja", 6, null, "/cashier" },
                    { 7, "pi pi-id-card", "Clientes", 7, null, "/clients" },
                    { 8, "pi pi-wifi", "Servicios", 8, null, "/services" }
                });

            migrationBuilder.InsertData(
                table: "methodpayment",
                columns: new[] { "methodpaymentid", "description" },
                values: new object[,]
                {
                    { 1, "Efectivo" },
                    { 2, "Tarjeta de crédito" },
                    { 3, "Tarjeta de débito" },
                    { 4, "Transferencia bancaria" },
                    { 5, "Débito automático" }
                });

            migrationBuilder.InsertData(
                table: "rol",
                columns: new[] { "rolid", "rolname" },
                values: new object[,]
                {
                    { 1, "ADMIN" },
                    { 2, "GESTOR" },
                    { 3, "CAJERO" },
                    { 4, "CLIENTE" }
                });

            migrationBuilder.InsertData(
                table: "service",
                columns: new[] { "serviceid", "created_at", "created_by", "servicedescription", "servicename", "price", "speed_mbps", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Internet de fibra óptica para uso básico: navegación, correo y redes sociales.", "Plan Básico", 20.00m, 100, null, null },
                    { 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Internet de fibra óptica para el hogar: streaming HD y teletrabajo.", "Plan Hogar", 30.00m, 300, null, null },
                    { 3, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Internet de fibra óptica de alto rendimiento: gaming, 4K y múltiples dispositivos.", "Plan Pro", 45.00m, 600, null, null }
                });

            migrationBuilder.InsertData(
                table: "statuscontract",
                columns: new[] { "statusid", "description" },
                values: new object[,]
                {
                    { "CAN", "Contrato cancelado" },
                    { "REN", "Renovación de servicio" },
                    { "SUS", "Contrato sustituido" },
                    { "VIG", "Contrato vigente" }
                });

            migrationBuilder.InsertData(
                table: "userstatus",
                columns: new[] { "statusid", "description" },
                values: new object[,]
                {
                    { "ACT", "Activo" },
                    { "BLO", "Bloqueado" },
                    { "INA", "Inactivo" },
                    { "PEN", "Pendiente de aprobación" }
                });

            migrationBuilder.InsertData(
                table: "device",
                columns: new[] { "deviceid", "created_at", "created_by", "devicename", "service_serviceid", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "ONT fibra óptica", 1, null, null },
                    { 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Router WiFi 5", 1, null, null },
                    { 3, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "ONT fibra óptica", 2, null, null },
                    { 4, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Router WiFi 6", 2, null, null },
                    { 5, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "ONT fibra óptica", 3, null, null },
                    { 6, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Router WiFi 6 Mesh", 3, null, null },
                    { 7, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Repetidor Mesh", 3, null, null }
                });

            migrationBuilder.InsertData(
                table: "rol_menu",
                columns: new[] { "menu_menuid", "rol_rolid" },
                values: new object[,]
                {
                    { 1, 1 },
                    { 2, 1 },
                    { 3, 1 },
                    { 4, 1 },
                    { 8, 1 },
                    { 1, 2 },
                    { 3, 2 },
                    { 4, 2 },
                    { 5, 2 },
                    { 1, 3 },
                    { 6, 3 },
                    { 7, 3 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_attention_attentionstatus_statusid",
                table: "attention",
                column: "attentionstatus_statusid");

            migrationBuilder.CreateIndex(
                name: "IX_attention_attentiontype_attentiontypeid",
                table: "attention",
                column: "attentiontype_attentiontypeid");

            migrationBuilder.CreateIndex(
                name: "IX_attention_client_clientid",
                table: "attention",
                column: "client_clientid");

            migrationBuilder.CreateIndex(
                name: "IX_attention_turn_turnid",
                table: "attention",
                column: "turn_turnid");

            migrationBuilder.CreateIndex(
                name: "UX_cash_session_open_cash",
                table: "cash_session",
                column: "cash_cashid",
                unique: true,
                filter: "[closed_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_cash_session_open_user",
                table: "cash_session",
                column: "user_userid",
                unique: true,
                filter: "[closed_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_client_identification",
                table: "client",
                column: "identification",
                unique: true,
                filter: "[is_deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_contract_client_clientid_statuscontract_statusid",
                table: "contract",
                columns: new[] { "client_clientid", "statuscontract_statusid" });

            migrationBuilder.CreateIndex(
                name: "IX_contract_methodpayment_methodpaymentid",
                table: "contract",
                column: "methodpayment_methodpaymentid");

            migrationBuilder.CreateIndex(
                name: "IX_contract_service_serviceid",
                table: "contract",
                column: "service_serviceid");

            migrationBuilder.CreateIndex(
                name: "IX_contract_statuscontract_statusid",
                table: "contract",
                column: "statuscontract_statusid");

            migrationBuilder.CreateIndex(
                name: "IX_device_service_serviceid",
                table: "device",
                column: "service_serviceid");

            migrationBuilder.CreateIndex(
                name: "IX_menu_parent_id",
                table: "menu",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_client_clientid",
                table: "payments",
                column: "client_clientid");

            migrationBuilder.CreateIndex(
                name: "IX_payments_contract_contractid",
                table: "payments",
                column: "contract_contractid");

            migrationBuilder.CreateIndex(
                name: "IX_rol_rolname",
                table: "rol",
                column: "rolname",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_rol_menu_menu_menuid",
                table: "rol_menu",
                column: "menu_menuid");

            migrationBuilder.CreateIndex(
                name: "IX_turn_attended_by",
                table: "turn",
                column: "attended_by");

            migrationBuilder.CreateIndex(
                name: "IX_turn_attentiontype_attentiontypeid",
                table: "turn",
                column: "attentiontype_attentiontypeid");

            migrationBuilder.CreateIndex(
                name: "IX_turn_cash_cashid_status",
                table: "turn",
                columns: new[] { "cash_cashid", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_turn_date",
                table: "turn",
                column: "date");

            migrationBuilder.CreateIndex(
                name: "IX_turn_usergestorid",
                table: "turn",
                column: "usergestorid");

            migrationBuilder.CreateIndex(
                name: "IX_user_email_hash",
                table: "user",
                column: "email_hash",
                unique: true,
                filter: "[is_deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_user_identification_hash",
                table: "user",
                column: "identification_hash",
                unique: true,
                filter: "[is_deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_user_rol_rolid",
                table: "user",
                column: "rol_rolid");

            migrationBuilder.CreateIndex(
                name: "IX_user_username_normalized",
                table: "user",
                column: "username_normalized",
                unique: true,
                filter: "[is_deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_user_userstatus_statusid",
                table: "user",
                column: "userstatus_statusid");

            migrationBuilder.CreateIndex(
                name: "IX_usercash_cash_cashid",
                table: "usercash",
                column: "cash_cashid");

            // Stored procedures / funciones: mismo texto que Backend/Database/*.sql (embebidos).
            migrationBuilder.Sql(DatabaseScripts.Read(DatabaseScripts.GenerateTurnCode));
            migrationBuilder.Sql(DatabaseScripts.Read(DatabaseScripts.TurnsAttendedToday));
            migrationBuilder.Sql(DatabaseScripts.Read(DatabaseScripts.DashboardIndicators));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_dashboard_indicators;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS dbo.fn_turns_attended_today;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_generate_turn_code;");

            migrationBuilder.DropTable(
                name: "attention");

            migrationBuilder.DropTable(
                name: "cash_session");

            migrationBuilder.DropTable(
                name: "device");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropTable(
                name: "rol_menu");

            migrationBuilder.DropTable(
                name: "turn_sequence");

            migrationBuilder.DropTable(
                name: "usercash");

            migrationBuilder.DropTable(
                name: "attentionstatus");

            migrationBuilder.DropTable(
                name: "turn");

            migrationBuilder.DropTable(
                name: "contract");

            migrationBuilder.DropTable(
                name: "menu");

            migrationBuilder.DropTable(
                name: "attentiontype");

            migrationBuilder.DropTable(
                name: "cash");

            migrationBuilder.DropTable(
                name: "user");

            migrationBuilder.DropTable(
                name: "client");

            migrationBuilder.DropTable(
                name: "methodpayment");

            migrationBuilder.DropTable(
                name: "service");

            migrationBuilder.DropTable(
                name: "statuscontract");

            migrationBuilder.DropTable(
                name: "rol");

            migrationBuilder.DropTable(
                name: "userstatus");
        }
    }
}
