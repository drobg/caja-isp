namespace CajaIsp.Domain.Entities;

// Catálogos del esquema. Datos de referencia sembrados en la migración; sin auditoría ni eliminación lógica.

/// <summary>Tabla <c>rol</c>.</summary>
public class Role
{
    public int Id { get; private set; }
    public string Name { get; private set; } = null!;

    private Role() { }
    public Role(int id, string name) { Id = id; Name = name; }
}

/// <summary>Tabla <c>userstatus</c> (ACT, INA, BLO, PEN).</summary>
public class UserStatus
{
    public string Id { get; private set; } = null!;
    public string Description { get; private set; } = null!;

    private UserStatus() { }
    public UserStatus(string id, string description) { Id = id; Description = description; }
}

/// <summary>Tabla <c>statuscontract</c> (VIG, SUS, REN, CAN).</summary>
public class ContractStatus
{
    public string Id { get; private set; } = null!;
    public string Description { get; private set; } = null!;

    private ContractStatus() { }
    public ContractStatus(string id, string description) { Id = id; Description = description; }
}

/// <summary>Tabla <c>attentiontype</c> (AC, PS, CS, CF, CC): su id es el prefijo del código de turno.</summary>
public class AttentionType
{
    public string Id { get; private set; } = null!;
    public string Description { get; private set; } = null!;

    private AttentionType() { }
    public AttentionType(string id, string description) { Id = id; Description = description; }
}

/// <summary>Tabla <c>attentionstatus</c>.</summary>
public class AttentionStatus
{
    public int Id { get; private set; }
    public string Description { get; private set; } = null!;

    private AttentionStatus() { }
    public AttentionStatus(int id, string description) { Id = id; Description = description; }
}

/// <summary>Tabla <c>methodpayment</c>.</summary>
public class PaymentMethod
{
    public int Id { get; private set; }
    public string Description { get; private set; } = null!;

    private PaymentMethod() { }
    public PaymentMethod(int id, string description) { Id = id; Description = description; }
}
