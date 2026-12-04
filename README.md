# Caja ISP

Sistema de gestión de caja para un proveedor de internet: usuarios por rol con aprobación, cajas con bloqueo por sesión, turnos por tipo de atención, clientes, contratos, pagos e indicadores.

| Parte | Stack | Documentación |
|---|---|---|
| [`Backend/`](Backend) | .NET 10 · ASP.NET Core Web API · EF Core 10 · SQL Server 2022 · DDD · Serilog · JWT cifrado (JWE) | [Backend/README.md](Backend/README.md) |
| [`Frontend/`](Frontend) | Angular 22 (NgModules, carga diferida) · Optimus UI 2.2.1 (tema Aura) · chart.js | [Frontend/README.md](Frontend/README.md) |
| [`Backend/Database/`](Backend/Database) | **`CajaIsp_schema_seed.sql`**: script completo con el esquema y el seed (ver [Base de datos](#base-de-datos)). Además, cada stored procedure/función en su propio archivo: `sp_generate_turn_code`, `fn_turns_attended_today`, `sp_dashboard_indicators` | [Backend/README.md#base-de-datos](Backend/README.md#base-de-datos) |
| [`Backend/Postman/`](Backend/Postman) | Colección + environment, ejecutable en orden con el Collection Runner | |
| [`AI/`](AI) y [`.claude/skills/`](.claude/skills) | Prompts usados por fase, requisitos, bitácora y skills del agente | |

## Ejecutar con Docker (todo el sistema)

Requisitos: Docker con Compose v2.

```bash
cp .env.example .env          # variables y claves de DESARROLLO (cambiarlas fuera de este entorno)
docker compose up --build
```

La primera vez tarda unos minutos (descarga de imágenes y build). Al arrancar, la API aplica la migración (tablas, stored procedures, catálogos y menús) y crea los usuarios iniciales.

| Servicio | URL | Contenedor |
|---|---|---|
| Frontend | http://localhost:4200 | `cajaisp-frontend` (nginx: sirve el build y hace proxy de `/api` a la API) |
| API + Swagger | http://localhost:8080/swagger | `cajaisp-api` |
| Mailpit (correos de recuperación de contraseña) | http://localhost:8025 | `cajaisp-mailpit` |
| SQL Server | `localhost,1433` (usuario `sa`, contraseña `MSSQL_SA_PASSWORD` del `.env`) | `cajaisp-sqlserver` |

```
navegador ──► frontend (nginx :80 → host 4200) ──/api──► api (:8080) ──► sqlserver (:1433)
                                                            └──► mailpit (SMTP :1025)
```

El frontend y la API comparten origen a través del proxy de nginx, por eso el navegador no necesita CORS. El orden de arranque lo controlan healthchecks: la API espera a SQL Server y el frontend espera a que la API responda `GET /api/health`.

Comandos útiles:

```bash
docker compose ps                         # estado y salud de los servicios
docker compose logs -f api                # logs de la API (Serilog, consola)
docker compose exec api ls logs           # archivos de log rotativos (volumen api-logs)
docker compose down                       # detener (conserva la base de datos)
docker compose down -v                    # detener y borrar la base de datos y los logs
```

## Base de datos

Con Docker no hace falta ejecutar ningún script: la API aplica la migración y el seed al arrancar.

Para crear la base **sin la API** (o revisarla en SQL) está [`Backend/Database/CajaIsp_schema_seed.sql`](Backend/Database/CajaIsp_schema_seed.sql). Crea la base `CajaIsp` con todas las tablas, índices y llaves, los catálogos, los menús por rol, los servicios con equipos, las cajas, los stored procedures/funciones y los 4 usuarios iniciales con sus cajas.

```bash
docker compose up -d sqlserver
docker compose cp Backend/Database/CajaIsp_schema_seed.sql sqlserver:/tmp/
docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P 'CajaIsp_Dev2026!' -C -i /tmp/CajaIsp_schema_seed.sql
```

- Es idempotente: se puede ejecutar de nuevo sin duplicar datos.
- Registra la migración, así que la API puede arrancar después sobre esa misma base sin volver a aplicarla.
- Los correos e identificaciones de los usuarios están cifrados con las claves de desarrollo de `.env.example`.

Detalles en [Backend/README.md](Backend/README.md#base-de-datos).

## Usuarios iniciales

| Usuario | Rol | Contraseña |
|---|---|---|
| `admin001` | ADMIN | `Admin1234` |
| `gestor01` | GESTOR | `Admin1234` |
| `cajero01` | CAJERO (Caja 1) | `Admin1234` |
| `cajero02` | CAJERO (Caja 2) | `Admin1234` |

La contraseña sale de `SEED_DEFAULT_PASSWORD`. El rol CLIENTE no inicia sesión: es la entidad cliente que gestiona el cajero.

## Qué puede hacer cada rol

- **ADMIN:** dashboard de indicadores con filtro de fechas; usuarios gestores y cajeros (alta, edición, estado, aprobación de los creados por gestores, eliminación lógica y carga masiva `.xlsx`/`.csv`); cajas; servicios con sus equipos.
- **GESTOR:** crea usuarios (quedan pendientes de aprobación), asigna cajeros a cajas (máx. 2 por caja) y genera turnos por tipo de atención (`AC`, `PS`, `CS`, `CF`, `CC` + secuencia diaria, p. ej. `AC0001`).
- **CAJERO:** abre una de sus cajas (solo un cajero la opera a la vez), llama y atiende turnos, mantiene clientes (con carga masiva) y gestiona contratos: contratar, pagar, cambiar servicio o forma de pago y cancelar.

Todos ven una bienvenida con sus datos y los turnos atendidos hoy. El menú lateral se carga desde la base de datos según el rol.

## Desarrollo sin contenedores para la app

```bash
cp .env.example .env
docker compose up -d sqlserver mailpit             # base de datos y SMTP de pruebas
dotnet run --project Backend/src/CajaIsp.Api       # API en http://localhost:8080
cd Frontend && npm ci && npx ng serve              # front en http://localhost:4200 (proxy /api → 8080)
```

Detalles de configuración, arquitectura, seguridad, reglas de negocio y pruebas en los README de [Backend](Backend/README.md) y [Frontend](Frontend/README.md).

## Variables de entorno

Todas están documentadas en [`.env.example`](.env.example). Las obligatorias para la API son las claves de cifrado (`ENCRYPTION_KEY`, `ENCRYPTION_HMAC_KEY`), del JWT (`JWT_SIGNING_KEY`, `JWT_ENCRYPTION_KEY`) y la contraseña inicial (`SEED_DEFAULT_PASSWORD`): si falta el `.env`, `docker compose` se detiene indicando cuál falta. Los valores de ejemplo son solo para desarrollo; para generar claves nuevas:

```bash
python3 -c "import os,base64;print(base64.b64encode(os.urandom(32)).decode())"   # 32 bytes (JWT_SIGNING_KEY usa 64)
```

Cambiar `ENCRYPTION_KEY`/`ENCRYPTION_HMAC_KEY` con datos existentes impide descifrar los correos e identificaciones ya guardados: use siempre las mismas claves para la misma base de datos (o `docker compose down -v` para empezar de cero).
