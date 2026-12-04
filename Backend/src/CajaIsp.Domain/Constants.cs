namespace CajaIsp.Domain;

/// <summary>Nombres de rol (coinciden con <c>rol.rolname</c> y con el claim role del JWT).</summary>
public static class Roles
{
    public const string Admin = "ADMIN";
    public const string Gestor = "GESTOR";
    public const string Cajero = "CAJERO";
    public const string Cliente = "CLIENTE";

    public const int AdminId = 1, GestorId = 2, CajeroId = 3, ClienteId = 4;
}

/// <summary>Códigos de <c>userstatus</c>.</summary>
public static class UserStatuses
{
    public const string Active = "ACT";
    public const string Inactive = "INA";
    public const string Blocked = "BLO";
    public const string Pending = "PEN";
}

/// <summary>Códigos de <c>statuscontract</c>.</summary>
public static class ContractStatuses
{
    public const string Active = "VIG";
    public const string Substituted = "SUS";
    public const string Renewal = "REN";
    public const string Cancelled = "CAN";
}

/// <summary>Códigos de <c>attentiontype</c> (prefijo del código de turno).</summary>
public static class AttentionTypes
{
    public const string CustomerService = "AC";
    public const string ServicePayment = "PS";
    public const string ServiceChange = "CS";
    public const string PaymentMethodChange = "CF";
    public const string ContractCancellation = "CC";
}

/// <summary>Ids de <c>attentionstatus</c>.</summary>
public static class AttentionStatuses
{
    public const int InProgress = 1;
    public const int Completed = 2;
    public const int Cancelled = 3;
}

/// <summary>Estados del turno (<c>turn.status</c>).</summary>
public static class TurnStatuses
{
    public const string Pending = "PEN";
    public const string Called = "LLA";
    public const string Attended = "ATE";
    public const string Cancelled = "ANU";
}
