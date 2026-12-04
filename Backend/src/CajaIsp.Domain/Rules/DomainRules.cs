using System.Text.RegularExpressions;

namespace CajaIsp.Domain.Rules;

/// <summary>
/// Reglas de formato del enunciado. Se reutilizan en el dominio (invariantes) y en los validadores
/// de FluentValidation (mismos mensajes que el frontend).
/// </summary>
public static partial class DomainRules
{
    public const int UsernameMin = 8, UsernameMax = 20;
    public const int PasswordMin = 8, PasswordMax = 30;
    public const int IdentificationMin = 10, IdentificationMax = 13;
    public const int AddressMin = 20, AddressMax = 100;
    public const int PhoneMin = 10, PhoneMax = 13;
    public const int MaxUsersPerCash = 2;
    public const int MaxFailedLoginAttempts = 3;

    public static class Messages
    {
        public const string UsernameLength = "El nombre de usuario debe tener entre 8 y 20 caracteres.";
        public const string UsernameFormat = "El nombre de usuario solo admite letras y números, y debe contener al menos una letra y un número.";
        public const string UsernameDuplicated = "El nombre de usuario ya existe.";
        public const string PasswordLength = "La contraseña debe tener entre 8 y 30 caracteres.";
        public const string PasswordFormat = "La contraseña debe tener al menos un número y una letra mayúscula.";
        public const string IdentificationFormat = "La identificación debe tener entre 10 y 13 dígitos, solo números.";
        public const string AddressLength = "La dirección debe tener entre 20 y 100 caracteres.";
        public const string ReferenceLength = "La referencia de la dirección debe tener entre 20 y 100 caracteres.";
        public const string PhoneFormat = "El teléfono debe tener al menos 10 dígitos, solo números y empezar con 09.";
        public const string EmailFormat = "El correo electrónico no es válido.";
        public const string TurnCodeFormat = "El código de turno debe tener 2 letras mayúsculas y 4 números (ej. AC0001).";
    }

    [GeneratedRegex("^(?=.*[A-Za-z])(?=.*[0-9])[A-Za-z0-9]+$")]
    private static partial Regex UsernameRegex();

    [GeneratedRegex("^(?=.*[0-9])(?=.*[A-Z]).+$")]
    private static partial Regex PasswordRegex();

    [GeneratedRegex("^[0-9]{10,13}$")]
    private static partial Regex IdentificationRegex();

    [GeneratedRegex("^09[0-9]{8,11}$")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex("^[A-Z]{2}[0-9]{4}$")]
    private static partial Regex TurnCodeRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    public static bool IsValidUsernameLength(string? v) => v is { Length: >= UsernameMin and <= UsernameMax };
    public static bool IsValidUsernameFormat(string? v) => v is not null && UsernameRegex().IsMatch(v);
    public static bool IsValidUsername(string? v) => IsValidUsernameLength(v) && IsValidUsernameFormat(v);

    public static bool IsValidPasswordLength(string? v) => v is { Length: >= PasswordMin and <= PasswordMax };
    public static bool IsValidPasswordFormat(string? v) => v is not null && PasswordRegex().IsMatch(v);
    public static bool IsValidPassword(string? v) => IsValidPasswordLength(v) && IsValidPasswordFormat(v);

    public static bool IsValidIdentification(string? v) => v is not null && IdentificationRegex().IsMatch(v);
    public static bool IsValidAddress(string? v) => v is not null && v.Trim().Length is >= AddressMin and <= AddressMax;
    public static bool IsValidPhone(string? v) => v is not null && PhoneRegex().IsMatch(v);
    public static bool IsValidEmail(string? v) => v is { Length: <= 120 } && EmailRegex().IsMatch(v);
    public static bool IsValidTurnCode(string? v) => v is not null && TurnCodeRegex().IsMatch(v);

    public static string NormalizeUsername(string username) => username.Trim().ToUpperInvariant();
}
