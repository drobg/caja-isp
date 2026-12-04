using CajaIsp.Application.Common;
using CajaIsp.Application.Common.Import;
using CajaIsp.Application.Common.Security;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using CajaIsp.Domain.Rules;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CajaIsp.Application.Users;

public interface IUserBulkService
{
    Task<BulkImportResult> ImportAsync(Stream content, string fileName, CancellationToken ct = default);
    string GetCsvTemplate();
}

/// <summary>
/// Carga masiva de GESTOR/CAJERO desde .xlsx o .csv (solo ADMIN, los usuarios quedan activos).
/// Cada fila pasa por el mismo validador que el alta individual; las filas válidas se insertan
/// y las inválidas se reportan con su número de fila. Un error en una fila no detiene las demás.
/// </summary>
public sealed class UserBulkService(
    ITabularFileReader reader,
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ISensitiveDataHasher dataHasher,
    ICurrentUser currentUser,
    IValidator<CreateUserRequest> validator,
    TimeProvider time,
    ILogger<UserBulkService> logger) : IUserBulkService
{
    public static readonly string[] Columns = ["username", "password", "names", "lastnames", "email", "identification", "role"];

    public string GetCsvTemplate() =>
        string.Join(',', Columns) + "\n" +
        "cajero10,Cajero1234,Ana María,Pérez López,ana.perez@cajaisp.local,0912345678,CAJERO\n" +
        "gestor10,Gestor1234,Luis,Torres,luis.torres@cajaisp.local,0923456789,GESTOR\n";

    public async Task<BulkImportResult> ImportAsync(Stream content, string fileName, CancellationToken ct = default)
    {
        var rows = await reader.ReadAsync(content, fileName, ct);
        if (rows.Count == 0) throw new DomainException("El archivo no contiene filas de datos.");
        if (rows.Count > BulkImportLimits.MaxRows)
            throw new DomainException($"El archivo supera el máximo de {BulkImportLimits.MaxRows} filas por carga.");

        var missing = Columns.Where(c => !rows[0].Values.ContainsKey(c)).ToList();
        if (missing.Count > 0)
            throw new DomainException($"Faltan columnas obligatorias: {string.Join(", ", missing)}. Columnas esperadas: {string.Join(", ", Columns)}.");

        var errors = new List<BulkImportError>();
        var candidates = new List<Candidate>();
        var seenUsernames = new Dictionary<string, int>();
        var seenEmails = new Dictionary<string, int>();
        var seenIds = new Dictionary<string, int>();

        // 1) Validación de formato (mismas reglas y mensajes que el alta individual) y duplicados dentro del archivo.
        foreach (var row in rows)
        {
            var request = new CreateUserRequest(row.Get("username"), row.Get("password"), row.Get("names"),
                row.Get("lastnames"), row.Get("email"), row.Get("identification"), row.Get("role"));

            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                errors.Add(new BulkImportError(row.RowNumber, string.Join(" ", validation.Errors.Select(e => e.ErrorMessage).Distinct())));
                continue;
            }

            var candidate = new Candidate(row.RowNumber, request,
                DomainRules.NormalizeUsername(request.Username),
                dataHasher.HashEmail(request.Email),
                dataHasher.HashIdentification(request.Identification));

            // Primero se comprueban las tres claves; solo si la fila es aceptada se registran como vistas.
            var duplicate = DuplicateInFile(seenUsernames, candidate.UsernameNormalized, "El nombre de usuario")
                ?? DuplicateInFile(seenEmails, candidate.EmailHash, "El correo electrónico")
                ?? DuplicateInFile(seenIds, candidate.IdentificationHash, "La identificación");
            if (duplicate is not null)
            {
                errors.Add(new BulkImportError(row.RowNumber, duplicate));
                continue;
            }
            seenUsernames[candidate.UsernameNormalized] = row.RowNumber;
            seenEmails[candidate.EmailHash] = row.RowNumber;
            seenIds[candidate.IdentificationHash] = row.RowNumber;
            candidates.Add(candidate);
        }

        // 2) Unicidad contra la base de datos (una sola consulta para todo el archivo).
        var existing = await users.GetExistingKeysAsync(
            candidates.Select(c => c.UsernameNormalized).ToList(),
            candidates.Select(c => c.EmailHash).ToList(),
            candidates.Select(c => c.IdentificationHash).ToList(), ct);

        var toInsert = new List<Candidate>();
        foreach (var c in candidates)
        {
            var message =
                existing.UsernamesNormalized.Contains(c.UsernameNormalized) ? DomainRules.Messages.UsernameDuplicated :
                existing.EmailHashes.Contains(c.EmailHash) ? "El correo electrónico ya está registrado en otro usuario." :
                existing.IdentificationHashes.Contains(c.IdentificationHash) ? "La identificación ya está registrada en otro usuario." :
                null;
            if (message is not null) errors.Add(new BulkImportError(c.Row, message));
            else toInsert.Add(c);
        }

        // 3) Inserción. BCrypt es costoso (~100 ms por clave): se calcula en paralelo.
        if (toInsert.Count > 0)
        {
            var hashes = new string[toInsert.Count];
            Parallel.For(0, toInsert.Count, new ParallelOptions { CancellationToken = ct },
                i => hashes[i] = passwordHasher.Hash(toInsert[i].Request.Password));

            var now = time.GetUtcNow().UtcDateTime;
            for (var i = 0; i < toInsert.Count; i++)
            {
                var r = toInsert[i].Request;
                users.Add(User.Create(r.Username, r.Names, r.Lastnames, r.Email, toInsert[i].EmailHash,
                    r.Identification, toInsert[i].IdentificationHash, hashes[i], UserService.RoleId(r.Role),
                    currentUser.Role, currentUser.UserId, now));
            }
            await unitOfWork.SaveChangesAsync(ct);
        }

        var sorted = errors.OrderBy(e => e.Row).ToList();
        logger.LogInformation("Carga masiva de usuarios '{Archivo}' por {Admin}: {Total} filas, {Insertados} insertados, {Errores} con errores",
            fileName, currentUser.Username, rows.Count, toInsert.Count, sorted.Count);
        if (sorted.Count > 0)
            logger.LogWarning("Carga masiva de usuarios '{Archivo}': filas rechazadas {Filas}", fileName, string.Join(", ", sorted.Select(e => e.Row)));

        return new BulkImportResult(rows.Count, toInsert.Count, sorted);
    }

    private static string? DuplicateInFile(Dictionary<string, int> seen, string key, string field) =>
        seen.TryGetValue(key, out var firstRow) ? $"{field} está repetido en el archivo (fila {firstRow})." : null;

    private sealed record Candidate(int Row, CreateUserRequest Request, string UsernameNormalized, string EmailHash, string IdentificationHash);
}
