# Requisitos de la prueba (checklist)

Transcripción del enunciado de la prueba técnica. Marcar `[x]` solo cuando esté implementado **y verificado**.
(OBL) = obligatorio según el enunciado.

## Contexto de negocio
- [x] Cada caja: máximo 2 usuarios asignados; no pueden operar la caja al mismo tiempo
- [x] Roles: administradores, gestores, cajeros, clientes
- [x] Admin crea gestores y cajeros
- [x] Gestor asigna cajeros a cajas y asigna turnos por caja
- [x] Cajero maneja turnos y registra clientes; si el cliente existe se busca por identificación
- [x] Procesos de cajero: contratar servicio (datos personales + servicio + forma de pago), pagos, cambio de servicio, cambio de forma de pago, cancelación de contrato
- [x] Cliente se registra una sola vez (validado por identificación); datos: nombres, apellidos, identificación, correo, teléfono, dirección, referencia
- [x] Servicio: nombre, descripción, equipos, velocidad (Mbps), precio

## Backend — API REST
### 1. CRUD usuarios
- [x] Admin crea cajeros y gestores
- [x] Gestor crea cajeros y gestores, pero un admin debe aprobarlos
- [x] Username 8–20 caracteres
- [x] Username con letras y al menos un número, sin caracteres especiales
- [x] Username no duplicado
- [x] Password: ≥1 número, ≥1 mayúscula, 8–30 caracteres
- [x] Password, identificación y correo de usuarios **encriptados en BD**
### 2. CRUD clientes
- [x] Identificación 10–13, solo números
- [x] Dirección 20–100
- [x] Referencia 20–100
- [x] Teléfono ≥10 dígitos, solo números, empieza con 09
### 3. CRUD turnos
- [x] Descripción de 6 caracteres: 2 letras mayúsculas + 4 números
- [x] Prefijo según tipo de atención (AC0001 atención al cliente, PS0001 pago de servicio)
### 4. CRUD contrato
- [x] Cambio de servicio: contrato pasa a SUS, nuevo registro con estado de renovación, fecha fin se mantiene
- [x] Cancelación: actualiza estado y fecha fin
- [x] Cambio de forma de pago
### Notas técnicas
- [x] DDD u Onion
- [x] Eliminaciones lógicas
- [x] Swagger
- [x] Entity Framework o Dapper
- [x] (OBL) JWT con claims encriptadas
- [x] (OBL) Al menos 1 stored procedure o función

## Frontend
- [x] Login: recuperar contraseña
- [x] Login: validar que los datos se ingresen antes de consumir el servicio
- [x] Login: validar datos de entrada
- [x] Bienvenida: datos del usuario (todos los roles)
- [x] Bienvenida: total de turnos atendidos hoy (cajero: los suyos; gestor: los asignados por él a cajeros; admin: total)
- [x] Bienvenida (gestor): usuarios creados pendientes de aprobación
- [x] Dashboard (solo admin): indicadores de usuarios (sesión activa/inactiva, bloqueados, etc.)
- [x] Dashboard (solo admin): indicadores de cajas, cajeros y gestores con filtro de fechas
- [x] Admin: actualizar campos de cajeros y gestores
- [x] Admin: actualizar estado
- [x] Admin: carga masiva de gestores y cajeros (.xlsx o .csv)
- [x] Gestor: interfaz de asignación de turnos
- [x] Cajero: interfaz de procesos de caja (solo cajero)
- [x] Cajero: mantenimiento de clientes (solo cajero) — actualizar campos, actualizar estado, carga masiva (.xlsx o .csv)
- [x] (Destacado en rojo) Menú cargado desde la BD según el rol, en navbar o sidebar
- [x] (OBL) Desarrollo modularizado
- [x] (OBL) Rutas que cargan módulos (lazy loading)
- [x] (OBL) Protección de rutas
- [x] (Opcional) Interceptor que adjunta JWT, cabeceras, etc.
- [x] Mensajes de error y de éxito
- [x] Loading mientras procesa
- [x] Plantilla de diseño (Optimus UI, tema Aura)

## Entrega
- [ ] (OBL) Backend y frontend dockerizados y comunicados
- [x] (OBL) Serilog para creación, actualización y eliminación
- [x] (OBL) Serilog para errores, alertas e inicios de sesión
- [x] Carpeta con skills y prompts usados (`AI/`)
- [x] Repositorio con carpetas `Backend` y `Frontend`
- [x] (OBL) README.md de cada proyecto
- [x] Script de stored procedures/funciones (`Backend/Database/`)
- [x] Colección Postman con CRUD de cada tabla + registro de usuarios + login
- [ ] Primer commit al iniciar y último commit al terminar
