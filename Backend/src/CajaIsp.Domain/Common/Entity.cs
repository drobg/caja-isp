namespace CajaIsp.Domain.Common;

/// <summary>Entidad base con identificador entero (identity).</summary>
public abstract class Entity
{
    public int Id { get; protected set; }
}

/// <summary>Marca entidades con eliminación lógica (filtro global en EF).</summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }
    void SoftDelete();
}

/// <summary>Marca entidades con columnas de auditoría que llena el interceptor de EF.</summary>
public interface IAuditable
{
    DateTime CreatedAt { get; }
    DateTime? UpdatedAt { get; }
    int? CreatedBy { get; }
    int? UpdatedBy { get; }
    void MarkCreated(DateTime at, int? by);
    void MarkUpdated(DateTime at, int? by);
}

/// <summary>Entidad de negocio: auditoría + eliminación lógica.</summary>
public abstract class AuditableEntity : Entity, IAuditable, ISoftDeletable
{
    public bool IsDeleted { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public int? CreatedBy { get; private set; }
    public int? UpdatedBy { get; private set; }

    public virtual void SoftDelete() => IsDeleted = true;

    public virtual void Restore() => IsDeleted = false;

    public void MarkCreated(DateTime at, int? by)
    {
        CreatedAt = at;
        CreatedBy = by;
    }

    public void MarkUpdated(DateTime at, int? by)
    {
        UpdatedAt = at;
        UpdatedBy = by;
    }
}
