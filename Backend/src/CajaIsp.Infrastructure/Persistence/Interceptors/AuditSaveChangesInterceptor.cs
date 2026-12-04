using CajaIsp.Application.Common;
using CajaIsp.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace CajaIsp.Infrastructure.Persistence.Interceptors;

/// <summary>
/// 1) Llena columnas de auditoría (created_*/updated_*).
/// 2) Convierte los DELETE en eliminación lógica.
/// 3) Registra en Serilog cada creación, actualización y eliminación (entidad, id, usuario).
/// </summary>
public sealed class AuditSaveChangesInterceptor(
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<AuditSaveChangesInterceptor> logger) : SaveChangesInterceptor
{
    private readonly List<(EntityEntry Entry, string Action, string[] Properties)> _pending = [];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Prepare(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Prepare(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        Flush();
        return base.SavedChanges(eventData, result);
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Flush();
        return base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        _pending.Clear();
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _pending.Clear();
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void Prepare(DbContext? context)
    {
        if (context is null) return;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var userId = currentUser.UserId;
        _pending.Clear();

        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity is IAuditable addedAudit) addedAudit.MarkCreated(now, userId);
                    _pending.Add((entry, "Creación", []));
                    break;

                case EntityState.Deleted when entry.Entity is ISoftDeletable soft:
                    entry.State = EntityState.Modified;
                    soft.SoftDelete();
                    if (entry.Entity is IAuditable deletedAudit) deletedAudit.MarkUpdated(now, userId);
                    _pending.Add((entry, "Eliminación lógica", []));
                    break;

                case EntityState.Deleted:
                    _pending.Add((entry, "Eliminación", []));
                    break;

                case EntityState.Modified:
                    if (entry.Entity is IAuditable modifiedAudit) modifiedAudit.MarkUpdated(now, userId);
                    var softDeleted = entry.Entity is ISoftDeletable { IsDeleted: true }
                        && entry.Property(nameof(ISoftDeletable.IsDeleted)).IsModified;
                    var changed = entry.Properties
                        .Where(p => p.IsModified && p.Metadata.Name is not (nameof(IAuditable.UpdatedAt) or nameof(IAuditable.UpdatedBy)))
                        .Select(p => p.Metadata.Name)
                        .ToArray();
                    _pending.Add((entry, softDeleted ? "Eliminación lógica" : "Actualización", changed));
                    break;
            }
        }
    }

    private void Flush()
    {
        var userId = currentUser.UserId?.ToString() ?? "sistema";
        foreach (var (entry, action, properties) in _pending)
        {
            var entity = entry.Metadata.ClrType.Name;
            var key = string.Join(",", entry.Metadata.FindPrimaryKey()?.Properties
                .Select(p => entry.Property(p.Name).CurrentValue?.ToString()) ?? []);

            // Solo nombres de campos modificados, nunca valores (evita filtrar datos sensibles al log).
            if (properties.Length > 0)
                logger.LogInformation("{Accion} de {Entidad} Id={EntidadId} por usuario {UsuarioId}. Campos: {Campos}",
                    action, entity, key, userId, string.Join(", ", properties));
            else
                logger.LogInformation("{Accion} de {Entidad} Id={EntidadId} por usuario {UsuarioId}",
                    action, entity, key, userId);
        }
        _pending.Clear();
    }
}
