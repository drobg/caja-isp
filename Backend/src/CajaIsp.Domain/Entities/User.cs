using CajaIsp.Domain.Common;
using CajaIsp.Domain.Rules;

namespace CajaIsp.Domain.Entities;

/// <summary>
/// Tabla <c>user</c>. Email e identificación se guardan cifrados (AES-GCM, lo resuelve Infrastructure)
/// y sus columnas <c>*_hash</c> (HMAC) permiten unicidad y búsqueda. El dominio recibe los hashes ya calculados.
/// </summary>
public class User : AuditableEntity
{
    public string Username { get; private set; } = null!;
    public string UsernameNormalized { get; private set; } = null!;
    public string Names { get; private set; } = null!;
    public string Lastnames { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string EmailHash { get; private set; } = null!;
    public string Identification { get; private set; } = null!;
    public string IdentificationHash { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;

    public int RoleId { get; private set; }
    public Role? Role { get; private set; }
    public string StatusId { get; private set; } = null!;
    public UserStatus? Status { get; private set; }

    public int? ApprovedBy { get; private set; }
    public DateTime? ApprovedAt { get; private set; }

    public int FailedAttempts { get; private set; }
    public DateTime? LastLogin { get; private set; }
    public bool IsSessionActive { get; private set; }
    public string? ResetTokenHash { get; private set; }
    public DateTime? ResetTokenExpires { get; private set; }

    private User() { }

    /// <summary>
    /// Crea un usuario interno (GESTOR o CAJERO). Si lo crea un ADMIN queda activo y aprobado;
    /// si lo crea un GESTOR queda pendiente de aprobación.
    /// </summary>
    public static User Create(
        string username, string names, string lastnames,
        string email, string emailHash, string identification, string identificationHash,
        string passwordHash, int roleId, string? creatorRole, int? creatorId, DateTime now)
    {
        if (!DomainRules.IsValidUsernameLength(username)) throw new DomainException(DomainRules.Messages.UsernameLength);
        if (!DomainRules.IsValidUsernameFormat(username)) throw new DomainException(DomainRules.Messages.UsernameFormat);
        if (!DomainRules.IsValidEmail(email)) throw new DomainException(DomainRules.Messages.EmailFormat);
        if (!DomainRules.IsValidIdentification(identification)) throw new DomainException(DomainRules.Messages.IdentificationFormat);
        if (string.IsNullOrWhiteSpace(names) || string.IsNullOrWhiteSpace(lastnames))
            throw new DomainException("Nombres y apellidos son obligatorios.");

        var status = creatorRole switch
        {
            Roles.Admin => UserStatuses.Active,
            Roles.Gestor => UserStatuses.Pending,
            null => UserStatuses.Active, // seed / sistema
            _ => throw new DomainException("Solo administradores y gestores pueden crear usuarios."),
        };
        if (creatorRole is Roles.Admin or Roles.Gestor && roleId is not (Roles.GestorId or Roles.CajeroId))
            throw new DomainException("Solo se pueden crear usuarios con rol GESTOR o CAJERO.");

        var user = new User
        {
            Username = username.Trim(),
            UsernameNormalized = DomainRules.NormalizeUsername(username),
            Names = names.Trim(),
            Lastnames = lastnames.Trim(),
            Email = email.Trim(),
            EmailHash = emailHash,
            Identification = identification.Trim(),
            IdentificationHash = identificationHash,
            PasswordHash = passwordHash,
            RoleId = roleId,
            StatusId = status,
        };
        if (status == UserStatuses.Active)
        {
            user.ApprovedBy = creatorId;
            user.ApprovedAt = now;
        }
        return user;
    }

    /// <summary>
    /// Usuario semilla del sistema (admin001, gestor01, cajero01, cajero02), activo y sin aprobador.
    /// Permite cualquier rol (incluido ADMIN) pero aplica las mismas reglas de username que la app.
    /// </summary>
    public static User CreateSeed(
        string username, string names, string lastnames,
        string email, string emailHash, string identification, string identificationHash,
        string passwordHash, int roleId, DateTime now)
    {
        if (!DomainRules.IsValidUsernameLength(username)) throw new DomainException(DomainRules.Messages.UsernameLength);
        if (!DomainRules.IsValidUsernameFormat(username)) throw new DomainException(DomainRules.Messages.UsernameFormat);
        if (!DomainRules.IsValidEmail(email)) throw new DomainException(DomainRules.Messages.EmailFormat);
        if (!DomainRules.IsValidIdentification(identification)) throw new DomainException(DomainRules.Messages.IdentificationFormat);

        return new User
        {
            Username = username.Trim(),
            UsernameNormalized = DomainRules.NormalizeUsername(username),
            Names = names.Trim(),
            Lastnames = lastnames.Trim(),
            Email = email.Trim(),
            EmailHash = emailHash,
            Identification = identification.Trim(),
            IdentificationHash = identificationHash,
            PasswordHash = passwordHash,
            RoleId = roleId,
            StatusId = UserStatuses.Active,
            ApprovedAt = now,
        };
    }

    public void UpdateProfile(string names, string lastnames, string email, string emailHash,
        string identification, string identificationHash, int roleId)
    {
        if (!DomainRules.IsValidEmail(email)) throw new DomainException(DomainRules.Messages.EmailFormat);
        if (!DomainRules.IsValidIdentification(identification)) throw new DomainException(DomainRules.Messages.IdentificationFormat);
        if (roleId is not (Roles.GestorId or Roles.CajeroId) && roleId != RoleId)
            throw new DomainException("Solo se puede asignar el rol GESTOR o CAJERO.");
        Names = names.Trim();
        Lastnames = lastnames.Trim();
        Email = email.Trim();
        EmailHash = emailHash;
        Identification = identification.Trim();
        IdentificationHash = identificationHash;
        RoleId = roleId;
    }

    public void Approve(int adminId, DateTime now)
    {
        if (StatusId != UserStatuses.Pending) throw new DomainException("El usuario no está pendiente de aprobación.");
        StatusId = UserStatuses.Active;
        ApprovedBy = adminId;
        ApprovedAt = now;
    }

    public void ChangeStatus(string statusId)
    {
        if (statusId is not (UserStatuses.Active or UserStatuses.Inactive or UserStatuses.Blocked))
            throw new DomainException("Estado de usuario no válido.");
        if (StatusId == UserStatuses.Pending && statusId == UserStatuses.Active)
            throw new DomainException("Un usuario pendiente debe aprobarse, no activarse directamente.");
        StatusId = statusId;
        if (statusId == UserStatuses.Active) FailedAttempts = 0;
        if (statusId != UserStatuses.Active) IsSessionActive = false;
    }

    public bool CanLogin => StatusId == UserStatuses.Active && !IsDeleted;

    /// <summary>Registra un intento fallido. Devuelve true si el usuario quedó bloqueado.</summary>
    public bool RegisterFailedLogin()
    {
        FailedAttempts++;
        if (FailedAttempts >= DomainRules.MaxFailedLoginAttempts && StatusId == UserStatuses.Active)
        {
            StatusId = UserStatuses.Blocked;
            IsSessionActive = false;
            return true;
        }
        return false;
    }

    public void RegisterSuccessfulLogin(DateTime now)
    {
        FailedAttempts = 0;
        LastLogin = now;
        IsSessionActive = true;
    }

    public void Logout() => IsSessionActive = false;

    public void ChangePassword(string passwordHash)
    {
        PasswordHash = passwordHash;
        ResetTokenHash = null;
        ResetTokenExpires = null;
    }

    /// <summary>
    /// Restablece la contraseña con un token de recuperación válido. El usuario demostró ser dueño del
    /// correo, por lo que se reinician los intentos fallidos y, si estaba bloqueado por intentos, se reactiva.
    /// No reactiva usuarios inactivos ni pendientes (eso lo decide un administrador).
    /// </summary>
    public void ResetPassword(string passwordHash)
    {
        ChangePassword(passwordHash);
        FailedAttempts = 0;
        if (StatusId == UserStatuses.Blocked) StatusId = UserStatuses.Active;
        IsSessionActive = false;
    }

    public void SetResetToken(string tokenHash, DateTime expires)
    {
        ResetTokenHash = tokenHash;
        ResetTokenExpires = expires;
    }

    public bool IsResetTokenValid(string tokenHash, DateTime now) =>
        ResetTokenHash is not null && ResetTokenHash == tokenHash && ResetTokenExpires > now;

    public override void SoftDelete()
    {
        base.SoftDelete();
        IsSessionActive = false;
    }
}
