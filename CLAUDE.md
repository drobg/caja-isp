# Gestión de caja ISP (.NET + Angular)

Prueba técnica con tiempo limitado (8 h). Prioridad: **cumplir TODOS los obligatorios** antes que pulir.
Requisitos completos y checklist: `AI/REQUISITOS.md` (fuente de verdad). Progreso: `AI/BITACORA.md`.

## Reglas de trabajo
- Al iniciar sesión: lee `AI/REQUISITOS.md`, `AI/BITACORA.md` y `git log --oneline -15` para saber dónde quedó el trabajo.
- Trabaja SOLO la fase que indique el prompt. No adelantes fases ni refactorices lo ya hecho salvo que esté roto.
- El desarrollador audita cada fase y puede pedir correcciones; aplícalas sin rehacer lo que ya aprobó.
- Al terminar cada fase usa el skill `checkpoint` (compila, prueba, actualiza bitácora y checklist, commit).
- Commits pequeños y frecuentes (mínimo uno por fase), mensajes en español estilo Conventional Commits (`feat(backend): ...`).
- Si algo es ambiguo en el enunciado, decide lo razonable, sigue, y anótalo en `AI/BITACORA.md` sección "Decisiones".
- No uses librerías con licencia comercial: **NO MediatR, NO AutoMapper** (v13+/v15+ son de pago). Mapeo manual / servicios de aplicación.
- Código (identificadores) en inglés; textos al usuario, logs de negocio, README y comentarios en español.

## Stack (fijo, no cambiar)
- Backend: .NET 10 (SDK instalado 10.0.x), ASP.NET Core Web API con controllers, EF Core 10 + SQL Server 2022.
- Arquitectura **DDD**: `CajaIsp.Domain` (entidades ricas, value objects, reglas, enums, interfaces de repositorio) → `CajaIsp.Application` (servicios de aplicación/casos de uso, DTOs, FluentValidation) → `CajaIsp.Infrastructure` (EF Core, repositorios, migraciones, cripto, JWT, Excel) → `CajaIsp.Api` (controllers, middleware, Swagger, Serilog). Dependencias solo hacia adentro. Tests: `CajaIsp.Tests` (xUnit) para reglas de dominio.
- Frontend: Angular 22 (`npx @angular/cli@22 new ... --standalone=false`, Node 24) **con NgModules**, lazy loading por módulo de feature.
- UI: **Optimus UI** `@openng/optimus-ui@2.2.1` (MIT, fork comunitario de PrimeNG 21 con la misma API) + `@openng/optimus-ui-themes` (preset Aura) + `chart.js` para gráficos. **NO usar `primeng`**: desde v19 es de licencia comercial (PrimeUI, requiere license key).
  - Instalar con `npx ng add @openng/optimus-ui@2.2.1` (configura `provideOptimus({ theme: { preset: Aura } })`). Versiones exactas en `package.json` (sin `^`).
  - Imports por componente: `@openng/optimus-ui/table` → `TableModule`, `@openng/optimus-ui/button` → `ButtonModule`, etc. Selectores `p-*` iguales a PrimeNG (`p-table`, `p-button`, `p-toast`, `p-fileupload`, `p-chart`...). La documentación de PrimeNG 21 aplica cambiando `primeng/x` por `@openng/optimus-ui/x` y `providePrimeNG` por `provideOptimus`.
  - Para consultar la API de un componente usa el servidor MCP `optimus-ui` (ver `.mcp.json`) en vez de adivinar.
- Infra: Docker Compose con `sqlserver`, `api`, `frontend` (nginx sirve el build y hace proxy `/api` → `api`), `mailpit` (SMTP de pruebas para recuperar contraseña).

## Estructura del repositorio (exigida por la prueba)
```
/Backend      solución .NET (src/, tests/), Dockerfile, README.md
  /Database   scripts SQL: stored procedures/funciones + seed (entregable obligatorio)
  /Postman    colección + environment (entregable obligatorio)
/Frontend     app Angular, Dockerfile, nginx.conf, README.md
/AI           prompts, skills, requisitos y bitácora (entregable)
docker-compose.yml, .env.example, README.md (raíz)
```

## Decisiones de diseño ya tomadas (respétalas)
- **Esquema**: basado en el del PDF, adaptado a SQL Server (snake/minúsculas como en el PDF o PascalCase en EF, pero consistente). Cambios permitidos y ya decididos:
  - `service.price` → `decimal(10,2)`; agregar `service.speed_mbps int`; `device` = equipos del servicio.
  - `turn` agrega `attentiontype_attentiontypeid` (el código del turno depende del tipo de atención) y `status`.
  - `payments` agrega `contract_contractid` y `amount decimal(10,2)`.
  - Todas las tablas de negocio llevan `is_deleted bit` + `created_at/updated_at/created_by/updated_by`. **Eliminación lógica** con global query filters de EF.
  - Tablas nuevas: `menu` (id, label, icon, route, parent_id, order) y `rol_menu` → **el menú se carga desde BD según el rol**.
  - `user` agrega: `username_normalized`, `email_hash`, `identification`, `identification_hash`, `failed_attempts`, `last_login`, `is_session_active`, `reset_token_hash`, `reset_token_expires`.
  - Tabla `cash_session` (cash_id, user_id, opened_at, closed_at) para el bloqueo de caja.
- **Roles**: `ADMIN`, `GESTOR`, `CAJERO`, `CLIENTE` (cliente no inicia sesión; es la entidad `client`).
- **Estados de usuario** (`userstatus`): `ACT` activo, `INA` inactivo, `BLO` bloqueado (3 intentos fallidos), `PEN` pendiente de aprobación.
- **Estados de contrato**: `VIG` vigente, `SUS` sustituido, `REN` renovación de servicio, `CAN` cancelado.
- **Tipos de atención** (prefijo del turno): `AC` atención al cliente, `PS` pago de servicio, `CS` cambio de servicio, `CF` cambio de forma de pago, `CC` cancelación de contrato.
- **Cifrado**:
  - Contraseña: hash BCrypt (`BCrypt.Net-Next`). Nunca reversible.
  - Correo e identificación del **usuario**: AES-256-GCM (reversible, para mostrarlos) + columna `*_hash` HMAC-SHA256 determinista para unicidad y búsqueda. Implementado con `ValueConverter` de EF o en el repositorio. Claves desde configuración/env, nunca hardcodeadas en código.
- **JWT con claims encriptadas (OBLIGATORIO)**: emitir **JWE** (`SecurityTokenDescriptor.EncryptingCredentials`, `A256KW` + `A256CBC-HS512`) además de firmado. Claims: sub, username, role, cash_id (si aplica). Como el front no puede leer claims, existe `GET /api/auth/me`.
- **Caja**: máx. 2 cajeros asignados por caja (`usercash`). Solo uno puede operarla a la vez: `POST /api/cash/{id}/open` falla con 409 si otro usuario tiene una `cash_session` abierta; `close` la libera. Operaciones de cajero exigen sesión de caja abierta.
- **Usuarios**: ADMIN crea GESTOR/CAJERO en estado `ACT`. GESTOR crea GESTOR/CAJERO en estado `PEN`; ADMIN aprueba (`userapproval`, `dateapproval`).
- **Turnos**: código `XX9999` = prefijo del tipo de atención + secuencia de 4 dígitos por tipo y por día, generado por **stored procedure** `sp_generate_turn_code` (atómico, con lock). GESTOR crea/asigna turnos a cajas; CAJERO llama/atiende turnos y registra `attention`.
- **Contratos**: cambio de servicio → contrato actual pasa a `SUS`, se crea uno nuevo `REN` con el nuevo servicio y **la misma fecha fin**. Cancelación → `CAN` + `enddate = ahora`. Cambio de forma de pago → actualiza `methodpayment` (log de auditoría).
- **Stored procedures/funciones** (mín. 1, haremos 2-3): `sp_generate_turn_code`, `sp_dashboard_indicators(@from,@to)`, opcional `fn_turns_attended_today(@userId,@role)`. Se crean vía migración EF (`migrationBuilder.Sql`) **y** se guardan en `Backend/Database/*.sql`.
- **Carga masiva** (usuarios y clientes): el backend recibe el archivo (`multipart/form-data`), parsea `.xlsx` con ClosedXML y `.csv` con CsvHelper, valida fila por fila con las mismas reglas y devuelve resumen `{ total, insertados, errores: [{fila, mensaje}] }`.
- **Serilog**: consola + archivo rotativo (`logs/`), enrichers. Loguear: creación/actualización/eliminación (vía `SaveChangesInterceptor` con entidad, id, usuario), inicios de sesión (éxito/fallo/bloqueo), alertas (warnings de negocio) y errores (middleware global de excepciones → `ProblemDetails`).
- **Recuperar contraseña**: `POST /api/auth/forgot-password` genera token (hash guardado, expira 30 min) y envía correo a Mailpit; `POST /api/auth/reset-password` lo consume.
- **Seed** inicial: roles, estados, tipos de atención, métodos de pago, menús por rol, 3 servicios con equipos, 2 cajas, usuarios `admin001`/`gestor01`/`cajero01`/`cajero02` con contraseña `Admin1234` (documentar en README).

## Reglas de validación (backend con FluentValidation + frontend con Validators; mismos mensajes)
- Username: 8–20, solo letras y números, al menos una letra y un número, único.
- Password: 8–30, al menos un número y una mayúscula.
- Cliente: identificación solo números 10–13; dirección y referencia 20–100; teléfono solo números, ≥10 dígitos, empieza con `09`; correo válido; identificación única (un cliente se registra una sola vez; buscar por identificación).

## Entorno (NixOS)
- Máquina NixOS: no hay `apt`, no uses `sudo` para instalar. SDKs disponibles: .NET 10.0.404, Node 24, npm 11, Docker 29 + Compose v5.
- `dotnet-ef` como **herramienta local** (no global): `cd Backend && dotnet new tool-manifest && dotnet tool install dotnet-ef` → usar `dotnet ef ...` desde `Backend/`.
- Si un dotnet tool falla con "could not find .NET runtime": `export DOTNET_ROOT="$(dirname "$(readlink -f "$(which dotnet)")")"` en el mismo comando.
- Angular CLI sin instalación global: siempre `npx ng ...` / `npx @angular/cli@22 new ...`.
- SQL Server para desarrollo: el contenedor del `docker-compose.yml` (`docker compose up -d sqlserver`); no instalar nada en el host.

## Comandos
- Backend: `dotnet build Backend/CajaIsp.sln`, `dotnet test Backend/CajaIsp.sln`, `dotnet ef migrations add <Nombre> -p Backend/src/CajaIsp.Infrastructure -s Backend/src/CajaIsp.Api`
- Frontend: `cd Frontend && npm ci && npx ng build`, `npx ng serve`
- Todo: `docker compose up --build` → front http://localhost:4200, API/Swagger http://localhost:8080/swagger, Mailpit http://localhost:8025
