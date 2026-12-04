using CajaIsp.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CajaIsp.Infrastructure.Persistence.Configurations;

internal static class AuditMapping
{
    /// <summary>Columnas comunes de auditoría y eliminación lógica.</summary>
    public static void MapAudit<T>(this EntityTypeBuilder<T> b, string createdAt = "created_at", string createdBy = "created_by")
        where T : AuditableEntity
    {
        b.Property(e => e.IsDeleted).HasColumnName("is_deleted").HasDefaultValue(false);
        b.Property(e => e.CreatedAt).HasColumnName(createdAt);
        b.Property(e => e.CreatedBy).HasColumnName(createdBy);
        b.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        b.Property(e => e.UpdatedBy).HasColumnName("updated_by");
    }

    public const string NotDeleted = "[is_deleted] = 0";
}
