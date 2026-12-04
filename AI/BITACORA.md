# Bitácora de desarrollo asistido por IA

Registro que el agente actualiza al final de cada fase (skill `checkpoint`). La columna "Revisión" la completa el desarrollador tras auditar cada fase: qué verificó, qué rechazó y qué corrección pidió.

## Progreso por fase
| Fase | Estado | Commit | Notas | Revisión (desarrollador) |
|------|--------|--------|-------|--------------------------|
| 01 Dominio y base de datos | hecho | 90864dd | Solución DDD, dominio, EF Core 10 + migración InitialCreate (catálogos, menús, servicios, cajas), 3 SPs/función, Serilog, Swagger, ProblemDetails, `/api/health`. Se adelantó de la fase 02 el cifrado y el seed de usuarios | Build fallaba por un using faltante (01b). Faltaban el cifrado y el seed de usuarios (01c). Verificado en BD: 21 tablas, migración aplicada, `sp_generate_turn_code` → AC0001, AC0002, PS0001 (en transacción con rollback), `fn_turns_attended_today` y `sp_dashboard_indicators` responden, 4 usuarios con correo/identificación cifrados y password BCrypt, claves fuera del código, SQL sin duplicar en la migración, sin secretos en el commit. Pendiente: `admin01` no cumple el mínimo de 8 caracteres; se renombra en la fase 02. |
| 02 Seguridad y autenticación | parcial | | Ya hechos (en fase 01): AES-GCM + HMAC + BCrypt con claves desde configuración y seed de usuarios. Falta: JWT/JWE, login, bloqueo, `/me`, recuperar contraseña | |
| 03 Usuarios y cajas | pendiente | | | |
| 04 Clientes, turnos y contratos | pendiente | | | |
| 05 Indicadores, Postman y README backend | pendiente | | | |
| 06 Frontend base | pendiente | | | |
| 07 Frontend por rol | pendiente | | | |
| 08 Docker, verificación y entrega | pendiente | | | |

## Decisiones
<!-- Ambigüedades del enunciado y cómo se resolvieron -->
- **EF Core 10.0.15 fijado**: en NuGet la última versión es EF Core 11, que exige net11; el stack es .NET 10. `dotnet-ef` también va en 10.0.15 como herramienta local.
- **Nombres del esquema**: tablas y columnas iguales a las del PDF (`user`, `rol_rolid`, `usercreate`, `creationdate`...). Las columnas nuevas van en snake_case (`is_deleted`, `email_hash`, `attended_at`...). En `user`, la auditoría reutiliza `creationdate`/`usercreate` del PDF.
- **Columnas extra no listadas en CLAUDE.md**:
  - `user.names` y `user.lastnames`, para la bienvenida y la edición de usuarios.
  - `client.is_active`, para "actualizar estado" del cliente.
  - `turn.attended_by` y `turn.attended_at`, para contar los turnos atendidos por cajero y por día.
  - `cash.active` pasa a `bit`.
- **Secuencia de turnos**: tabla técnica `turn_sequence` (tipo, día, último número). `sp_generate_turn_code` la incrementa con `UPDLOCK/HOLDLOCK`, así el código es atómico aunque el turno se inserte después.
- **Fechas**: se guardan en UTC (`datetime2`). El "hoy" de los SPs usa la hora de Ecuador (`SA Pacific Standard Time`).
- **SPs**: un archivo por objeto en `Backend/Database/`, sin `GO`. Se embeben en Infrastructure y la migración ejecuta exactamente ese texto.
- **`sp_dashboard_indicators`**: devuelve un único result set `(category, indicator, value)` para consumirlo fácil desde EF.
- **Bloqueo de caja en BD**: índices únicos filtrados en `cash_session` (`closed_at IS NULL`), uno por caja y otro por usuario.
- **usercash**: desasignar es eliminación lógica; reasignar restaura el registro. Así se respeta la PK compuesta.
- **Cifrado**:
  - Correo e identificación del usuario se cifran con AES-256-GCM, transparente vía `ValueConverter` de EF. Formato: base64(nonce|tag|cipher).
  - Unicidad y búsqueda por HMAC-SHA256 (`*_hash`); el correo se normaliza en minúsculas antes del hash.
  - Las claves se leen de `Encryption:Key`/`Encryption:HmacKey` y se validan al arrancar.
- **Claves de desarrollo**: están en `appsettings.Development.json` y `.env.example`, marcadas como solo desarrollo. En otros entornos van por variables de entorno.
- **Seed de usuarios**: se crean al arrancar (`UserSeeder`, idempotente), no en la migración, porque necesitan las claves de cifrado y BCrypt. La contraseña viene de `Seed:DefaultPassword`. cajero01 queda asignado a Caja 1 y cajero02 a Caja 2.
- **`admin01`** tiene 7 caracteres y no cumple la regla de 8–20. Se mantiene el nombre pedido usando `User.CreateSeed`, que omite solo la regla de longitud. Los usuarios creados desde la app sí la cumplen.

## Pendientes / deuda conocida
- Verificación en BD a cargo del desarrollador: tablas, datos semilla, `sp_generate_turn_code` (AC0001, AC0002...), `fn_turns_attended_today`, `sp_dashboard_indicators`, usuarios semilla con correo/identificación cifrados y `GET /api/health`. Por eso no se marcaron en el checklist: eliminaciones lógicas, Swagger, cifrado en BD, SP, Serilog.
- `dotnet test` y el smoke test no los ejecutó el agente (los corre el desarrollador).
- docker-compose solo tiene `sqlserver`; `api`, `frontend` y `mailpit` van en la fase 08.
