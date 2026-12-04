---
name: ddd-slice
description: Receta para agregar una funcionalidad/entidad completa al backend .NET DDD del proyecto caja-isp (dominio, configuración EF, repositorio, servicio de aplicación, validador, controller, logs Serilog y request de Postman). Usar cada vez que se cree un CRUD o caso de uso nuevo en el backend.
---

# Vertical slice backend (DDD)

Sigue las capas de adentro hacia afuera. Mantén el mismo estilo que los slices ya existentes (revisa uno antes de empezar).

## 1. Domain (`CajaIsp.Domain`)
- Entidad con constructor/factory que valida invariantes; setters `private`; métodos de comportamiento con nombre de negocio (`Approve()`, `Cancel(DateTime now)`, `ChangeService(...)`), no setters públicos.
- Hereda de la base auditable (`Id`, `IsDeleted`, `CreatedAt`, `UpdatedAt`, `CreatedBy`, `UpdatedBy`) y expone `SoftDelete()`.
- Reglas de formato reutilizables como value objects o en una clase estática de reglas (`Username`, `Identification`, `TurnCode`...).
- Errores de negocio → `DomainException` (el middleware la mapea a 400/409).
- Interfaz de repositorio en Domain (`IXxxRepository`) + `IUnitOfWork`.

## 2. Infrastructure (`CajaIsp.Infrastructure`)
- `IEntityTypeConfiguration<T>`: nombre de tabla/columnas, longitudes, índices únicos (incluye `HasFilter("is_deleted = 0")` si aplica), `HasQueryFilter(e => !e.IsDeleted)`.
- Repositorio EF; registrar en el `DependencyInjection` de Infrastructure.
- Si cambia el modelo: `dotnet ef migrations add <Nombre>` (ver CLAUDE.md). SPs/funciones vía `migrationBuilder.Sql(...)` leyendo el mismo texto que se guarda en `Backend/Database/`.

## 3. Application (`CajaIsp.Application`)
- DTOs `XxxRequest` / `XxxResponse` (records). Mapeo manual con métodos de extensión (`ToResponse()`). Sin AutoMapper.
- `AbstractValidator<XxxRequest>` con FluentValidation, mensajes en español idénticos a los del front.
- Servicio de aplicación `IXxxService`/`XxxService`: orquesta repositorio + dominio + `IUnitOfWork.SaveChangesAsync`. Usa `ICurrentUser` para el usuario autenticado.
- Paginación/filtros en los listados (`page`, `pageSize`, `search`).

## 4. Api (`CajaIsp.Api`)
- Controller `api/<recurso>` con `[Authorize(Roles = "...")]` según el rol del enunciado.
- Verbos REST: GET lista, GET {id}, POST, PUT {id}, PATCH {id}/status si aplica, DELETE {id} (lógico). Acciones de negocio como `POST {id}/<accion>`.
- Respuestas: 200/201/204, errores como `ProblemDetails`. `[ProducesResponseType]` para Swagger.

## 5. Logs y entregables
- Crear/actualizar/eliminar ya se loguean por el `SaveChangesInterceptor`; agrega `logger.LogInformation` para acciones de negocio (aprobación, cambio de servicio, cancelación) y `LogWarning` para reglas violadas.
- Agrega los requests del recurso a `Backend/Postman/CajaIsp.postman_collection.json` (carpeta por recurso, usa `{{baseUrl}}` y `{{token}}`).
- Test unitario xUnit para las reglas de dominio nuevas.
- `dotnet build` debe pasar antes de seguir al siguiente slice.
