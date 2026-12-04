---
name: ng-feature
description: Receta para crear un módulo de feature Angular (NgModule con lazy loading, routing propio, guard por rol, servicio HTTP, formularios reactivos validados y componentes Optimus UI) en el frontend del proyecto caja-isp. Usar al crear cualquier pantalla/módulo nuevo del frontend.
---

# Feature module Angular

Obligatorio por la prueba: desarrollo modularizado, rutas que cargan módulos, rutas protegidas.

## Estructura
```
src/app/features/<feature>/
  <feature>.module.ts          // declara componentes, importa SharedModule + <Feature>RoutingModule
  <feature>-routing.module.ts  // RouterModule.forChild(routes)
  pages/<pagina>/...           // componentes de página (standalone: false)
  components/...               // componentes internos
  services/<feature>.service.ts // HttpClient → environment.apiUrl
  models/<feature>.models.ts   // interfaces que reflejan los DTOs del backend
```
- Generar con `npx ng g module features/<feature> --routing` y `npx ng g component features/<feature>/pages/<pagina> --standalone=false`.
- Registrar en `app-routing.module.ts` (dentro del layout autenticado):
  `{ path: '<ruta>', loadChildren: () => import('./features/<feature>/<feature>.module').then(m => m.<Feature>Module), canMatch: [authGuard, roleGuard], data: { roles: ['ADMIN'] } }`
- La `route` debe coincidir con la registrada en la tabla `menu` del seed del backend (el sidebar se construye desde `GET /api/menu`).

## Reglas
- Componentes Optimus UI (`@openng/optimus-ui/<componente>`, nunca `primeng`) vía `SharedModule` (re-exporta los módulos de Optimus UI usados, `ReactiveFormsModule`, pipes y componentes compartidos).
- Formularios reactivos con validadores de `shared/validators` (mismas reglas y mensajes que el backend); botón submit deshabilitado si el form es inválido; marcar como touched y mostrar errores bajo cada campo.
- No manejar token, loading ni errores en el componente: lo hace el interceptor (JWT + cabeceras + loading global + toast de error). En el componente solo `MessageService` para mensajes de éxito.
- Tablas: `p-table` con paginación, filtro de búsqueda y acciones (editar, cambiar estado, eliminar con `p-confirmDialog`).
- Carga masiva: `p-fileUpload` modo básico, `accept=".xlsx,.csv"`, envía `FormData` al endpoint `/bulk` y muestra el resumen de filas insertadas/errores en un diálogo.
- Al terminar: `npx ng build --configuration development` sin errores.
