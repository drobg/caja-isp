namespace CajaIsp.Application.Users;

/// <summary>Alta de GESTOR o CAJERO. Rol por nombre ("GESTOR" / "CAJERO").</summary>
public record CreateUserRequest(
    string Username,
    string Password,
    string Names,
    string Lastnames,
    string Email,
    string Identification,
    string Role);

/// <summary>Campos editables por el ADMIN. Username y contraseña no se editan aquí.</summary>
public record UpdateUserRequest(
    string Names,
    string Lastnames,
    string Email,
    string Identification,
    string Role);

/// <summary>Nuevo estado: ACT, INA o BLO (PEN solo se resuelve con /approve).</summary>
public record ChangeUserStatusRequest(string Status);

public record UserQuery(int Page = 1, int PageSize = 10, string? Search = null, string? Status = null, string? Role = null);

public record UserResponse(
    int Id,
    string Username,
    string Names,
    string Lastnames,
    string Email,
    string Identification,
    string Role,
    string Status,
    string StatusDescription,
    bool IsSessionActive,
    int FailedAttempts,
    DateTime? LastLogin,
    DateTime CreatedAt,
    int? CreatedBy,
    string? CreatedByUsername,
    int? ApprovedBy,
    string? ApprovedByUsername,
    DateTime? ApprovedAt);
