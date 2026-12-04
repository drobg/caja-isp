# Caja ISP — Frontend

Aplicación Angular 22 (**NgModules**, carga diferida por módulo, zoneless) con **Optimus UI 2.2.1**
(fork MIT de PrimeNG 21, tema Aura) e iconos `@openng/icons`.

## Requisitos
- Node 24 y npm 11.
- La API corriendo en `http://localhost:8080` (ver `../Backend/README.md` o, desde la raíz, `docker compose up -d --build api`).

## Ejecutar en desarrollo
```bash
npm ci
npx ng serve        # http://localhost:4200
```
`ng serve` redirige `/api` a `http://localhost:8080` (`proxy.conf.json`), así que no hace falta CORS.
En Docker, nginx hace lo mismo hacia el contenedor `api`.

Build de producción: `npx ng build` (salida en `dist/caja-isp/browser`).

## Docker
`Dockerfile` multi-etapa (contexto: esta carpeta): `node:24-alpine` instala con `npm ci` y compila en
modo producción; `nginx:1.28-alpine` sirve el resultado con [`nginx.conf`](nginx.conf):
- proxy de `/api/` al servicio `api:8080` (mismo origen, sin CORS), con el DNS de Docker resuelto en cada petición;
- rutas de la SPA (`/login`, `/reset-password?token=...`, etc.) → `index.html` sin caché; archivos con hash con caché larga;
- `client_max_body_size 6m` para las cargas masivas (la API acepta hasta 5 MB), gzip y cabeceras de seguridad básicas.

Se levanta con todo el sistema desde la raíz: `docker compose up --build` → http://localhost:4200
(ver el [README principal](../README.md)).

## Usuarios de prueba
| Usuario | Rol | Contraseña |
|---|---|---|
| `admin001` | ADMIN | `Admin1234` |
| `gestor01` | GESTOR | `Admin1234` |
| `cajero01` / `cajero02` | CAJERO | `Admin1234` |

Los correos de recuperación de contraseña llegan a Mailpit: http://localhost:8025.

## Estructura
```
src/app
├── core/            singletons: servicios (auth, menú, carga), interceptores, guards, modelos
│   ├── interceptors/  JWT + cabeceras, indicador de carga global, errores → toast
│   └── guards/        authGuard, guestGuard, roleGuard (canMatch + data.roles)
├── shared/          SharedModule (re-exporta Optimus UI y formularios), validadores, pipes y diálogo de carga masiva
├── layout/          plantilla autenticada (barra superior + menú lateral desde la BD), 404, 403
└── features/        módulos lazy
    ├── auth/          login, recuperar y restablecer contraseña (públicas)
    ├── home/          bienvenida (GET /api/dashboard/welcome)
    ├── dashboard/     indicadores del ADMIN con filtro de fechas y gráficos (chart.js)
    ├── users/         usuarios GESTOR/CAJERO: CRUD, estado, aprobación, carga masiva (ADMIN); alta pendiente (GESTOR)
    ├── cashes/        cajas: CRUD (ADMIN), asignación de cajeros y cierre forzado (ADMIN/GESTOR)
    ├── turns/         asignación de turnos a cajas (GESTOR)
    ├── services/      planes de internet con sus equipos (ADMIN)
    ├── clients/       mantenimiento de clientes con carga masiva (CAJERO)
    └── cashier/       procesos de caja: abrir/cerrar caja, cola de turnos, atención, contratos y pagos (CAJERO)
```

## Decisiones
- **Sesión**: el token es un JWE (claims cifradas) que el navegador no puede leer; por eso el login
  devuelve los datos del usuario y existe `GET /api/auth/me`. Token y usuario se guardan en
  `localStorage`; al vencer el token la sesión se cierra sola, y cualquier 401 devuelve al login.
- **Menú**: se carga desde la base de datos (`GET /api/menu`, tablas `menu` y `rol_menu`). Las rutas
  además están protegidas por rol en el front (`roleGuard`) y en la API (`[Authorize(Roles=...)]`).
- **Validaciones**: `shared/validators/app-validators.ts` aplica las mismas reglas y mensajes que el
  backend (usuario, contraseña, identificación, teléfono, dirección, correo); el formulario no se envía
  si es inválido.
- **Errores**: los `ProblemDetails` de la API se muestran en un toast con su mensaje; los formularios
  que manejan su propio error (login, restablecer contraseña) lo muestran en línea.
- **Fechas**: la API trabaja en UTC; el pipe `appDate` las muestra en hora de Ecuador (UTC-5).
- Sin `primeng` (licencia comercial desde v19): se usa `@openng/optimus-ui` (MIT).
