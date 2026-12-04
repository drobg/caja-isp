# Bitácora de desarrollo asistido por IA

Registro que el agente actualiza al final de cada fase (skill `checkpoint`). La columna "Revisión" la completa el desarrollador tras auditar cada fase: qué verificó, qué rechazó y qué corrección pidió.

## Progreso por fase
| Fase | Estado | Commit | Notas | Revisión (desarrollador) |
|------|--------|--------|-------|--------------------------|
| 01 Dominio y base de datos | hecho | 90864dd | Solución DDD, dominio, EF Core 10 + migración InitialCreate (catálogos, menús, servicios, cajas), 3 SPs/función, Serilog, Swagger, ProblemDetails, `/api/health`. Se adelantó de la fase 02 el cifrado y el seed de usuarios | Build fallaba por un using faltante (01b). Faltaban el cifrado y el seed de usuarios (01c). Verificado en BD: 21 tablas, migración aplicada, `sp_generate_turn_code` → AC0001, AC0002, PS0001 (en transacción con rollback), `fn_turns_attended_today` y `sp_dashboard_indicators` responden, 4 usuarios con correo/identificación cifrados y password BCrypt, claves fuera del código, SQL sin duplicar en la migración, sin secretos en el commit. Pendiente: `admin01` no cumple el mínimo de 8 caracteres; se renombra en la fase 02. |
| 02 Seguridad y autenticación | hecho | bbd925e | JWE (HS512 + A256KW/A256CBC-HS512), login con bloqueo al 3er intento (423), `/me`, logout, recuperar contraseña vía Mailpit, `GET /api/menu` por rol, códigos HTTP revisados, Swagger con Bearer, Postman Auth/Menu. Seed renombrado a `admin001` | `admin01` no cumplía el mínimo de 8 caracteres; renombrado a `admin001` y sin excepción en el seed (02). Faltaba el menú y los códigos HTTP de bloqueado/pendiente/inactivo eran 401; los logins fallidos dejaban stack trace (02b). Verificado con la API: token JWE de 5 partes (A256KW + A256CBC-HS512), `/me` con datos descifrados, bloqueo al 3er intento, correo de recuperación en Mailpit y reset que desbloquea, menú distinto para admin/gestor/cajero, códigos 401/400/423/403 correctos, logs WRN sin stack trace, Swagger con Bearer. |
| 03 Usuarios y cajas | hecho | 3fcc007 | CRUD de usuarios GESTOR/CAJERO (ADMIN crea ACT, GESTOR crea PEN y ADMIN aprueba), búsqueda paginada, pendientes, cambio de estado, eliminación lógica, carga masiva .xlsx/.csv con resumen por fila; CRUD de cajas, asignación de cajeros (máx. 2), abrir/cerrar caja con bloqueo (409) y token nuevo, cierre forzado; Postman Users/Cashes; tests de lector de archivos y carga masiva. Incluye corrección CS8602 de MenuRepository (02c) | Build con warning CS8602 (02c). Swagger daba 500 por `[FromForm] IFormFile` en la carga masiva (03b). Un cajero no asignado recibía 404 "la caja no existe" en vez de 403 (03c). Aprobé las decisiones del agente: logout libera la caja, los ADMIN no se gestionan por la API, hash BCrypt en paralelo en la carga masiva (inserciones secuenciales) y xlsx ilegible → 400. Verificado con la API: gestor crea en PEN y solo el admin aprueba, validaciones de username/password/rol con 400 y duplicado 409, login 403 para PEN/INA, eliminación lógica (`is_deleted=1`, GET 404), máx. 2 cajeros por caja (409), solo rol CAJERO asignable, apertura concurrente 409, logout libera la caja, carga masiva CSV con errores por fila y duplicados en el archivo, logs de creación/actualización/eliminación y de negocio, Swagger con 21 rutas. Datos de prueba eliminados. |
| 04 Clientes, turnos y contratos | hecho | 4eac8eb | Clientes (solo CAJERO): CRUD, búsqueda por identificación, estado, eliminación lógica y carga masiva .xlsx/.csv. Contratos (CAJERO con caja abierta): contratar con cliente existente o nuevo en una operación, pagos, cambio de servicio (SUS → REN misma fecha fin), cambio de forma de pago, cancelación (CAN + fin = ahora). Turnos: GESTOR crea con `sp_generate_turn_code`, reasigna y anula; CAJERO ve su cola, llama y atiende (registra `attention`). Catálogos de solo lectura. Postman Catalogs/Clients/Contracts/Turns; tests de reglas y carga masiva de clientes. Sin migración nueva | Sin correcciones. Verificado con la API: validaciones de cliente (identificación, teléfono 09, dirección/referencia) con 400, duplicado 409, búsqueda por identificación, solo el cajero gestiona clientes (admin 403), carga masiva con filas inválidas y duplicadas contra la BD, no se contrata con cliente inactivo (400), no se elimina cliente con contrato vigente (409). Turnos `AC0001`, `PS0001`, `AC0002` generados por el SP; el cajero sin caja abierta recibe 409; cola, llamar y atender con cliente. Contratos verificados en BD: VIG → SUS + REN con la misma fecha fin, cambio de forma de pago, pago con el precio del plan, cancelación CAN con fin = hoy, sin pagos ni cambios sobre contratos no vigentes. Logs de negocio presentes. Dejé datos de prueba para el dashboard. |
| 05 Indicadores, Postman y README backend | hecho | 139c052 | `GET /api/dashboard/welcome` (datos del usuario, turnos atendidos hoy por rol con `fn_turns_attended_today`, pendientes de aprobación para ADMIN/GESTOR) y `GET /api/dashboard/indicators` (ADMIN, `sp_dashboard_indicators` agrupado por categoría, rango ≤ 366 días). CRUD de servicios con equipos (ADMIN). Colección Postman reestructurada para ejecutarse en orden (login por carpeta, datos únicos por pre-request, tests de código, logout al final). `Backend/README.md`. Corrección del SP: contratos nuevos vs. cambios de servicio. Sin migración nueva | La colección de Postman fallaba al ejecutarse en orden porque el logout de Auth invalidaba el token (05b). El dashboard contaba los cambios de servicio por el estado actual: un REN cancelado pasaba a contarse como contrato nuevo (05c); se corrigió en el SP sin cambiar el esquema y lo apliqué en mi BD local (una BD nueva lo toma de la migración). Aprobé la decisión del agente: cambiar el precio de un servicio afecta a los contratos vigentes desde su próximo pago, porque el contrato no guarda precio (como el esquema del PDF); los pagos ya registrados conservan su monto. Verificado con la API: bienvenida por rol (admin total, gestor sus turnos asignados + pendientes de aprobación, cajero los suyos), dashboard solo para admin (gestor 403) con usuarios, roles, cajas, actividad y turnos por caja/cajero/gestor, filtro de fechas y rango invertido 400; conteo final 2 nuevos, 1 cambio, 1 cancelado. Newman: 18/18 aserciones sin fallos. Dockerfile de la API queda para la fase 08. |
| 06 Frontend base | hecho | 291dc50 | Angular 22 con NgModules (zoneless) + Optimus UI 2.2.1 (Aura, textos en español) + `@openng/icons`. Core: sesión con el JWE y el usuario (cierre automático al vencer), menú desde `GET /api/menu`, interceptores (JWT y cabeceras, carga global, errores ProblemDetails → toast, 401 → login), guards `authGuard`/`guestGuard`/`roleGuard` (canMatch). Shared: validadores con los mismos mensajes del backend, pipes `fieldError` y `appDate` (UTC → Ecuador). Auth lazy (login, recuperar y restablecer contraseña), layout con barra superior y menú lateral por rol, bienvenida lazy, rutas del menú protegidas por rol con pantalla provisional para la fase 07, 403/404, proxy de desarrollo, `Frontend/README.md` | La raíz `/` quedaba en blanco con y sin sesión, y `/reset-password` sin token mostraba el formulario (06b). Probado en navegador real con Playwright CLI (Chrome headless, con capturas): login con botón deshabilitado y mensajes de validación sin llamar a la API, error de credenciales en el formulario, login de admin/gestor/cajero, menú distinto por rol cargado desde `/api/menu`, bienvenida con datos del usuario, turnos de hoy según rol y pendientes de aprobación, guards (rol sin acceso → Acceso denegado, sin sesión → login con returnUrl, logueado → /login redirige a /home), logout, 404, raíz redirigiendo según sesión, recuperación completa desde la UI (correo validado → Mailpit → enlace → nueva contraseña → login), enlace inválido manejado. Interceptores de token/cabeceras, loading y errores registrados. Sin errores de JavaScript. |
| 07 Frontend por rol | hecho | | Módulos lazy por rol. ADMIN: dashboard (rango de fechas, cifras por categoría y barras de turnos por caja/cajero/gestor con vista de tabla), usuarios (CRUD, estado, aprobación, carga masiva con plantilla), cajas (CRUD, asignación de cajeros máx. 2, cierre forzado), servicios con equipos. GESTOR: usuarios (consulta y alta pendiente), cajas (asignación), turnos (genera con el SP, reasigna, anula). CAJERO: clientes (CRUD, estado, carga masiva) y procesos de caja (abrir/cerrar caja con token nuevo, cola con refresco cada 20 s, llamar, atender buscando al cliente por identificación, contratar con cliente existente o nuevo, pagar, cambiar servicio o forma de pago, cancelar). Shared: diálogo de carga masiva, campos del cliente, directiva `appMoney`, pipe `money`. Layout en grid | |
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
- **Usuario administrador semilla**:
  - Fase 01: `admin01` tenía 7 caracteres y se aceptó con una excepción a la regla de longitud en `User.CreateSeed`.
  - Fase 02: se renombró a **`admin001`** (correo `admin001@cajaisp.local`) y se quitó la excepción. Todos los usuarios, también los semilla, cumplen la regla de 8–20 caracteres.
- **JWT**: JWE firmado con HS512 y cifrado (A256KW + A256CBC-HS512).
  - Claims: `sub`, `username`, `role`, `jti` y `cash_id`. `cash_id` solo va si el cajero tiene una sesión de caja abierta; al abrir o cerrar caja (fase 03) se debe emitir un token nuevo.
  - Claves en `Jwt:SigningKey` (≥64 bytes) y `Jwt:EncryptionKey` (32 bytes), validadas al arrancar.
  - El front no puede leer el JWE, por eso el login devuelve también los datos del usuario y existe `GET /api/auth/me`.
- **Sesión validada en cada request**: `OnTokenValidated` consulta en BD que el usuario siga `ACT` y con `is_session_active`. Así el logout, el bloqueo y la inactivación invalidan el token de inmediato, al costo de una consulta liviana por request.
- **Autorización por defecto**: política fallback que exige usuario autenticado. Solo login, forgot/reset password y health llevan `[AllowAnonymous]`.
- **Códigos HTTP del login**:
  - 400: campos vacíos.
  - 401: usuario o contraseña incorrectos.
  - 403: contraseña correcta pero usuario `PEN` o `INA`. Se responde después de validar la clave para no revelar el estado de la cuenta.
  - 423: usuario `BLO`. Se responde antes de validar la clave para que no se puedan seguir probando contraseñas; también al 3er intento fallido.
  - Los intentos fallidos solo cuentan para cuentas activas.
- **Otros códigos HTTP**:
  - Todo 401 lleva `WWW-Authenticate: Bearer`.
  - 404/405 de rutas responden con ProblemDetails.
  - El 400 automático de model binding sale en español.
  - SMTP caído responde 503.
- **Logs de errores**: el request logging de Serilog va por fuera de `UseExceptionHandler`, así registra el estado final (401, 423...) y no la excepción en tránsito. El log propio de `ExceptionHandlerMiddleware` se silencia y `GlobalExceptionHandler` es el único que registra excepciones: Warning sin stack trace para negocio, validación y autenticación; Error solo para fallos inesperados.
- **Recuperar contraseña**:
  - Responde igual exista o no el correo, para no enumerar cuentas.
  - Token aleatorio de 32 bytes; en BD se guarda solo su hash HMAC. Vence en 30 min y es de un solo uso.
  - El reset **desbloquea** a un usuario `BLO`, porque demostró ser dueño del correo. No reactiva `INA` ni `PEN`.
  - Solo se permite para usuarios `ACT`/`BLO`.
- **Menú**: `GET /api/menu` usa el rol del token y devuelve un árbol (`children` por `parent_id`). Un submenú asignado sin su padre se muestra como raíz.
- **Mailpit** se agregó a docker-compose (fijado en `v1.33.1`) para probar la recuperación en desarrollo.
- **Fase 03 – usuarios**:
  - Por API solo se gestionan GESTOR y CAJERO; un ADMIN como destino responde 404 (evita que un admin se bloquee o elimine a sí mismo).
  - La búsqueda por correo o identificación es exacta (por hash), porque están cifrados; username, nombres y apellidos admiten búsqueda parcial.
  - Desactivar, bloquear o eliminar un usuario cierra su sesión de caja; eliminarlo también da de baja sus asignaciones.
  - Cambiar de rol a un cajero con caja abierta o asignaciones responde 409.
- **Fase 03 – carga masiva**: máx. 500 filas y 5 MB; CSV con `,` o `;` (Excel en español). Cada fila pasa por el mismo validador que el alta individual y se detectan duplicados dentro del archivo y contra la BD. Los hashes BCrypt se calculan en paralelo. Archivo ilegible → 400. Swashbuckle exige envolver el `IFormFile` en una clase `[FromForm]` (03b).
- **Fase 03 – cajas**:
  - Abrir y cerrar caja emiten un token nuevo (con/sin `cash_id`).
  - El logout también cierra la caja abierta, para no dejarla bloqueada al otro cajero asignado.
  - ADMIN/GESTOR tienen `force-close` para liberar una caja abandonada (se registra como Warning).
  - Desactivar o eliminar una caja exige que no esté abierta ni tenga turnos pendientes (409).
  - Un cajero que abre o consulta una caja que existe pero no tiene asignada recibe **403 "No está asignado a esta caja."**, no 404 (03c: el 404 ocultaba la razón real).
- **Fase 04 – caja abierta**: contratos, pagos y atención de turnos exigen que el cajero tenga una caja abierta (se verifica en BD, no solo con el claim `cash_id`); sin ella → 409. El mantenimiento de clientes no la exige.
- **Fase 04 – clientes**: solo CAJERO, como dice el enunciado. La identificación no se edita (clave de negocio). Desactivar o eliminar un cliente con contratos vigentes → 409.
- **Fase 04 – contratos**:
  - `POST /api/contracts` recibe `clientId` (cliente existente) **o** `client` (datos personales del nuevo), no ambos; el cliente nuevo y el contrato se guardan en un solo `SaveChanges` (overload de dominio `Contract.Create(Client, ...)`).
  - Duración 1–36 meses (12 por defecto). Un cliente no puede tener dos contratos vigentes del mismo servicio (409). Un cliente inactivo no puede contratar.
  - El pago sin monto cobra el precio mensual del servicio. ADMIN y GESTOR solo consultan contratos.
- **Fase 04 – turnos**:
  - Solo el GESTOR crea y reasigna turnos; la caja destino debe estar activa y con al menos un cajero asignado (409).
  - El cajero solo opera turnos de su caja abierta (403 "El turno pertenece a otra caja.") y tiene un solo turno llamado a la vez (409). Atender registra la `attention` como completada.
  - `sp_generate_turn_code` usa su propia transacción: si luego falla el guardado del turno queda un número sin usar (se acepta; no se exige numeración sin huecos). Los `THROW 5000x` del SP se traducen a 400/409.
  - El listado filtra por día de negocio (hoy por defecto) con desfase fijo UTC-5, sin `TimeZoneInfo`, para no depender de tzdata en el contenedor.
- **Fase 05 – bienvenida e indicadores**:
  - Bienvenida en un solo endpoint para todos los roles; ADMIN ve todos los pendientes de aprobación y GESTOR solo los que creó.
  - Indicadores: sin fechas = hoy (hora de Ecuador); con una sola fecha = ese día; hasta < desde → 400; rango máximo 366 días. Los títulos de categoría se resuelven en la API.
  - **Contratos nuevos vs. cambios de servicio** (05c): el SP clasificaba por el estado actual, y un REN cancelado (pasa a CAN) se contaba como contrato nuevo. Sin cambiar el esquema: SUS es estado final y cada cambio de servicio genera exactamente uno en el mismo guardado que el REN (el interceptor usa un solo `now` por `SaveChanges`). Cambios = SUS con `updated_at` en el periodo; nuevos = creados en el periodo − cambios. Las BD ya migradas deben re-ejecutar `Backend/Database/03_sp_dashboard_indicators.sql` (la migración lee el script vigente, las instalaciones nuevas ya lo tienen).
- **Fase 05 – servicios**: CRUD del ADMIN en `api/catalogs/services` (para cubrir "CRUD de cada tabla"). Editar reemplaza la lista de equipos (conserva, da de baja lógica y agrega). Eliminar exige que no haya contratos vigentes (409). Cambiar el precio afecta a los contratos vigentes desde su próximo pago, porque el contrato no guarda precio propio (como en el esquema del enunciado); se registra como Warning.
- **Fase 05 – Postman** (05b): ejecutable completa con el Collection Runner. Cada carpeta inicia sesión con su rol, los datos únicos se generan en pre-request, cada request verifica su código esperado y el logout va en la carpeta final. La carga masiva necesita archivo (sin él, 400 esperado) y el reset de contraseña se omite si no se copió el token de Mailpit.

- **Fase 06 – frontend base**:
  - Sesión (token JWE + usuario) en `localStorage` para sobrevivir a recargas; se descarta si ya venció y se cierra sola al vencer. Cualquier 401 con sesión iniciada vuelve al login (`?reason=expired`).
  - El front consume siempre `/api` relativo: en desarrollo `proxy.conf.json` → `localhost:8080`, en Docker nginx. Sin CORS.
  - `roleGuard` con `canMatch`: el módulo de otro rol no se descarga; sin permiso → aviso y `/forbidden`. Roles por ruta iguales a `rol_menu` del seed.
  - Los errores de la API se muestran en toast desde el interceptor; login y restablecer contraseña los muestran en el formulario (`SKIP_ERROR_TOAST`). Los componentes solo emiten los mensajes de éxito.
  - Las fechas de la API (UTC sin zona) se muestran en hora de Ecuador con el pipe `appDate`.
  - Tema Aura fijo en claro (`darkModeSelector: '.app-dark'`) para no mezclar estilos propios con el modo oscuro del sistema.
  - Raíz `/` → `/home` con sesión y `/login` sin ella (06b: quedaba en blanco porque la ruta vacía del módulo de auth también coincidía). `/reset-password` sin token, o con un token que no tiene el formato de la API (base64url de 43 caracteres), muestra "enlace no válido" y ofrece solicitar uno nuevo (06b); el token se lee de forma reactiva por si se reutiliza el componente.

- **Fase 07 – frontend por rol**:
  - El GESTOR ve el listado de usuarios en solo lectura y crea usuarios pendientes; editar, cambiar estado, aprobar, eliminar y la carga masiva son del ADMIN (como en la API).
  - Los turnos solo se generan para hoy (el SP numera por día); al crear se ofrecen solo cajas activas con al menos un cajero asignado.
  - Procesos de caja: el panel de atención permite consultar clientes y contratos aun sin turno llamado; "Finalizar atención" exige turno llamado y cliente. Las acciones del contrato se resaltan según el tipo de atención del turno (AC/PS/CS/CF/CC). La cola se refresca cada 20 s sin indicador de carga; el panel solo se reinicia cuando cambia el id del turno en atención (07c).
  - Usuarios y clientes: columnas compactadas y "Acciones" fija a la derecha (07b). El layout es un grid: la columna del menú se estira con el contenido y su contenido es sticky (07b).
  - **Montos** (07d/07e): `p-inputnumber` con es-EC solo acepta coma decimal y toma el punto como miles ("27.5" → 275), así que los montos se ingresan con la directiva `appMoney` (acepta punto o coma; con ambos, el último separador es el decimal y los demás son de miles; máx. 2 decimales). Los montos se muestran siempre con punto decimal ($1,234.50, pipe `money` / `formatMoney`), igual que se escriben; fechas y textos siguen en es-EC. En el dashboard "Monto recaudado" usa `money` y los conteos usan coma de miles.

## Pendientes / deuda conocida
- `dotnet test` y el smoke test no los ejecuta el agente (los corre el desarrollador).
- docker-compose tiene `sqlserver` y `mailpit`; `api` y `frontend` van en la fase 08.
- `ng build`/`ng serve` y la prueba en navegador los ejecuta el desarrollador.
