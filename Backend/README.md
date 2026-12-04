# Caja ISP — Backend

API REST para la gestión de caja de un proveedor de internet: usuarios y aprobación, cajas y su bloqueo por sesión, turnos, clientes, contratos, pagos e indicadores.

**Stack:** .NET 10, ASP.NET Core Web API (controllers), EF Core 10 + SQL Server 2022, FluentValidation, Serilog, Swagger, xUnit. Sin MediatR ni AutoMapper (mapeo manual).

## Arquitectura (DDD)

```
src/
  CajaIsp.Domain          Entidades ricas (User, Cash, Turn, Client, Contract...), reglas (DomainRules),
                          constantes de negocio, excepciones e interfaces de repositorio. Sin dependencias.
  CajaIsp.Application     Casos de uso (servicios de aplicación), DTOs, validadores FluentValidation,
                          puertos (ITabularFileReader, IDashboardQueries, IEmailSender, IJwtTokenGenerator...).
  CajaIsp.Infrastructure  EF Core (DbContext, configuraciones, migraciones, seed), repositorios, cifrado,
                          JWT/JWE, correo SMTP, lectura de .xlsx/.csv, consultas a SPs/funciones.
  CajaIsp.Api             Controllers, autenticación JWT, middleware de errores (ProblemDetails), Swagger, Serilog.
tests/
  CajaIsp.Tests           Reglas de dominio, cifrado, JWT, carga masiva e indicadores.
Database/                 Stored procedures y funciones (fuente única; la migración ejecuta este mismo texto).
Postman/                  Colección + environment.
```

Las dependencias van solo hacia adentro: `Api → Application → Domain` e `Infrastructure → Application/Domain`.

## Requisitos

- .NET SDK 10.0.x
- Docker (SQL Server 2022 y Mailpit se levantan con el `docker-compose.yml` de la raíz)

## Ejecución en desarrollo

```bash
# 1. Base de datos y SMTP de pruebas (desde la raíz del repositorio)
cp .env.example .env
docker compose up -d sqlserver mailpit

# 2. API (aplica migraciones, SPs y seed al arrancar)
dotnet run --project Backend/src/CajaIsp.Api
```

- API: http://localhost:8080 — Swagger: http://localhost:8080/swagger
- Mailpit (correos de recuperación de contraseña): http://localhost:8025
- Health check: `GET /api/health`

`appsettings.Development.json` ya trae la cadena de conexión al contenedor y claves **de desarrollo**. En otros entornos todo se pasa por variables de entorno (ver `.env.example`, que documenta cada una con su nombre `Seccion__Clave`).

## Docker

`Dockerfile` multi-etapa (contexto: esta carpeta): `sdk:10.0` restaura y publica, `aspnet:10.0` ejecuta como el usuario sin privilegios `app` en el puerto 8080. Los scripts de `Database/` se copian porque la migración los embebe; `appsettings.Development.json` no entra a la imagen (en el contenedor toda la configuración llega por variables de entorno).

Se levanta junto con el resto desde la raíz con `docker compose up --build` (ver el [README principal](../README.md)). El servicio `api` espera a que SQL Server esté sano, aplica migraciones y seed al arrancar, expone `GET /api/health` como healthcheck y guarda los logs en el volumen `api-logs`.

### Comandos útiles

```bash
dotnet build Backend/CajaIsp.sln
dotnet test Backend/CajaIsp.sln

# EF Core (herramienta local, desde Backend/)
cd Backend && dotnet tool restore
dotnet ef migrations add <Nombre> -p src/CajaIsp.Infrastructure -s src/CajaIsp.Api
dotnet ef database drop -f -p src/CajaIsp.Infrastructure -s src/CajaIsp.Api
```

## Usuarios iniciales (seed)

| Usuario    | Rol    | Contraseña  | Notas |
|------------|--------|-------------|-------|
| `admin001` | ADMIN  | `Admin1234` | |
| `gestor01` | GESTOR | `Admin1234` | |
| `cajero01` | CAJERO | `Admin1234` | Asignado a Caja 1 |
| `cajero02` | CAJERO | `Admin1234` | Asignado a Caja 2 |

También se siembran: roles, estados, tipos de atención, formas de pago, menús por rol, 3 servicios con equipos y 2 cajas. La contraseña viene de `Seed:DefaultPassword`.

## Configuración

| Sección | Claves | Descripción |
|---|---|---|
| `ConnectionStrings` | `Default` | SQL Server |
| `Database` | `ApplyMigrationsOnStartup` | Aplica migraciones (tablas, SPs, catálogos) al arrancar |
| `Encryption` | `Key`, `HmacKey` | AES-256-GCM y HMAC-SHA256 (32 bytes base64 cada una). **Obligatorias** |
| `Jwt` | `SigningKey` (64 B), `EncryptionKey` (32 B), `Issuer`, `Audience`, `ExpirationMinutes` | Token firmado y cifrado |
| `Smtp` | `Host`, `Port`, `EnableSsl`, `From`, `FromName` | Envío de correos (Mailpit en desarrollo) |
| `PasswordReset` | `FrontendUrl`, `TokenMinutes` | Enlace y vigencia del token de recuperación |
| `Seed` | `Enabled`, `DefaultPassword` | Usuarios iniciales |
| `Swagger` / `Cors` | `Enabled` / `AllowedOrigins` | |

Las claves se validan al arrancar: si faltan o tienen un tamaño incorrecto la API no inicia.

## Seguridad

- **Contraseñas:** BCrypt (work factor 11), nunca reversibles.
- **Correo e identificación del usuario:** cifrados con AES-256-GCM mediante `ValueConverter` de EF (se descifran para mostrarlos). Unicidad y búsqueda por columnas `*_hash` HMAC-SHA256 deterministas.
- **JWT con claims cifradas (JWE):** firmado HS512 y cifrado `A256KW` + `A256CBC-HS512`. Claims: `sub`, `username`, `role`, `jti` y `cash_id` (si el cajero tiene una caja abierta). Como el frontend no puede leer el token, existe `GET /api/auth/me`.
- **Sesión validada en cada petición:** el usuario debe seguir `ACT` y con sesión activa (logout, bloqueo o desactivación invalidan el token de inmediato).
- **Login:** bloqueo al 3er intento fallido. Códigos: 400 campos vacíos, 401 credenciales incorrectas, 403 cuenta pendiente/inactiva, 423 bloqueada.
- **Recuperar contraseña:** token aleatorio de un solo uso (se guarda solo su hash), vence en 30 min, enviado a Mailpit. Responde igual exista o no el correo.
- **Autorización:** todo endpoint exige autenticación salvo login, recuperar/restablecer contraseña y health. Roles con `[Authorize(Roles = ...)]`.

## Reglas de negocio principales

- **Usuarios:** ADMIN crea GESTOR/CAJERO activos; GESTOR los crea pendientes (`PEN`) y un ADMIN los aprueba. Username 8–20 (letras y números, al menos uno de cada, único); contraseña 8–30 con al menos un número y una mayúscula.
- **Cajas:** máximo 2 cajeros asignados. Solo uno puede operarla a la vez (409 si otro la tiene abierta; reforzado con índice único filtrado en BD). Abrir/cerrar caja devuelve un token nuevo. El logout libera la caja.
- **Turnos:** código `XX9999` = prefijo del tipo de atención (`AC`, `PS`, `CS`, `CF`, `CC`) + secuencia diaria por tipo, generado de forma atómica por `sp_generate_turn_code`. El GESTOR los crea y asigna a cajas; el CAJERO, con su caja abierta, los llama y atiende.
- **Clientes:** solo CAJERO. Identificación única (10–13 dígitos), teléfono `09` + ≥10 dígitos, dirección y referencia 20–100.
- **Contratos (CAJERO con caja abierta):** contratar (cliente existente o nuevo en la misma operación), pagos, cambio de servicio (contrato actual `SUS` → nuevo `REN` con la misma fecha fin), cambio de forma de pago, cancelación (`CAN` + fecha fin = ahora).
- **Eliminación lógica** en todas las tablas de negocio (filtro global de EF), con auditoría `created_at/updated_at/created_by/updated_by`.
- **Carga masiva** de usuarios (ADMIN) y clientes (CAJERO) desde `.xlsx` o `.csv` (`,` o `;`): máx. 500 filas y 5 MB; cada fila se valida con las mismas reglas que el alta individual y se responde `{ total, inserted, errors: [{ row, message }] }`.

## Base de datos

Scripts en [`Database/`](Database), ejecutados por la migración `InitialCreate` (no hace falta correrlos a mano):

| Objeto | Uso |
|---|---|
| `sp_generate_turn_code` | Código de turno atómico (tabla `turn_sequence` con `UPDLOCK/HOLDLOCK`) |
| `fn_turns_attended_today(@userId, @role)` | Turnos atendidos hoy: cajero los suyos, gestor los que asignó, admin el total |
| `sp_dashboard_indicators(@from, @to)` | Indicadores del dashboard (usuarios, roles, cajas, periodo, por caja/cajero/gestor) |

Las fechas se guardan en UTC; "hoy" se calcula en hora de Ecuador (UTC-5).

### Script completo: `Database/CajaIsp_schema_seed.sql`

Crea la base `CajaIsp` desde cero sin la API: todas las tablas, índices y llaves, catálogos (roles, estados, tipos de atención, formas de pago), menús por rol, servicios con equipos, cajas, los stored procedures/funciones y los 4 usuarios iniciales con sus cajas asignadas.

```bash
# Con el contenedor de SQL Server levantado (desde la raíz del repositorio)
docker compose cp Backend/Database/CajaIsp_schema_seed.sql sqlserver:/tmp/
docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P 'CajaIsp_Dev2026!' -C -i /tmp/CajaIsp_schema_seed.sql
```

- Es **idempotente**: registra la migración en `__EFMigrationsHistory`, así que la API arranca sin volver a aplicarla y el seeder no duplica usuarios.
- La parte del esquema sale de `dotnet ef migrations script --idempotent` (no se edita a mano). EF deja los `CREATE OR ALTER PROCEDURE` dentro de `IF … BEGIN`, lo que no es T-SQL válido, así que en ese tramo van los mismos `Database/0*.sql`, cada uno en su propio lote. La sección de usuarios va al final.
- Activa `QUOTED_IDENTIFIER` y `ANSI_NULLS` al inicio, porque sqlcmd los deja apagados y los índices únicos filtrados los necesitan.
- Los correos e identificaciones de los usuarios están cifrados con las claves **de desarrollo** de `.env.example`. Con otras claves, omita esa sección y deje que la API cree los usuarios al arrancar.
- El nombre no empieza con `0` a propósito: los `0*.sql` se embeben en la migración.

## Endpoints

| Recurso | Ruta base | Roles |
|---|---|---|
| Autenticación | `/api/auth` (`login`, `me`, `logout`, `forgot-password`, `reset-password`) | público / autenticado |
| Menú por rol (desde BD) | `GET /api/menu` | autenticado |
| Bienvenida / indicadores | `/api/dashboard` (`welcome`, `indicators?from&to`) | todos / ADMIN |
| Usuarios | `/api/users` (CRUD, `pending`, `{id}/status`, `{id}/approve`, `bulk`) | ADMIN, GESTOR |
| Cajas | `/api/cashes` (CRUD, `{id}/users`, `{id}/open`, `{id}/close`, `{id}/force-close`) | ADMIN, GESTOR, CAJERO |
| Catálogos y servicios | `/api/catalogs` (`services` CRUD, `payment-methods`, `attention-types`, `contract-statuses`) | autenticado / ADMIN edita |
| Clientes | `/api/clients` (CRUD, `by-identification/{id}`, `{id}/status`, `bulk`) | CAJERO |
| Contratos y pagos | `/api/contracts` (`change-service`, `change-payment-method`, `cancel`, `payments`) | CAJERO opera; ADMIN/GESTOR consultan |
| Turnos | `/api/turns` (crear, `{id}/cash`, `{id}/cancel`, `queue`, `{id}/call`, `{id}/attend`) | GESTOR / CAJERO |

El detalle (cuerpos, códigos de respuesta) está en Swagger y en la colección Postman.

### Errores

Todas las respuestas de error usan `ProblemDetails` (`application/problem+json`) con mensajes en español y `traceId`:
400 validación o regla de negocio · 401 no autenticado · 403 sin permiso · 404 no existe · 409 conflicto (duplicados, caja ocupada, límites) · 423 usuario bloqueado · 503 SMTP no disponible.

## Postman

1. Importe `Postman/CajaIsp.postman_collection.json` y `Postman/CajaIsp.postman_environment.json`.
2. Seleccione el environment **Caja ISP - Local** y ejecute la colección completa con el **Collection Runner** (o request por request, en orden).
3. Cada carpeta inicia sesión con el rol que necesita ("Login como ..."); el token queda en `{{token}}`. Los datos únicos se generan en un pre-request (se puede ejecutar varias veces) y cada request verifica su código esperado, incluidos los casos de error.
4. Flujo: usuarios (ADMIN crea, GESTOR crea pendiente y ADMIN aprueba) → cajas (asignación, abrir/cerrar, cierre forzado) → servicios → clientes → contratos (con caja abierta) → turnos (GESTOR crea, CAJERO llama y atiende) → logout al final.
5. La carga masiva necesita seleccionar un archivo (sin él responde 400) y "Restablecer contraseña" se omite si `resetToken` está vacío (cópielo del correo en Mailpit).

## Logs (Serilog)

Consola y archivo rotativo diario en `logs/caja-isp-YYYYMMDD.log` (14 días, 10 MB por archivo), con máquina, entorno e hilo.

- **Creación / actualización / eliminación:** interceptor de EF (`AuditSaveChangesInterceptor`) con entidad, id, usuario y campos modificados.
- **Inicios de sesión:** éxito, fallo, bloqueo y cuentas no permitidas.
- **Alertas de negocio:** `Warning` (cierres forzados, cajas ocupadas, cambios de precio, filas rechazadas en cargas masivas...).
- **Errores:** middleware global → `Error` con stack trace solo para fallos inesperados.

## Pruebas

```bash
dotnet test Backend/CajaIsp.sln
```

Cubren reglas de dominio (usuario, caja, contrato, turno, cliente, servicio), validaciones, cifrado AES-GCM/HMAC, emisión y validación del JWE, lectura de `.xlsx`/`.csv`, cargas masivas e indicadores.
