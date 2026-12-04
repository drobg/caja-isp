using CajaIsp.Application.Common;
using CajaIsp.Application.Common.Import;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CajaIsp.Application.Clients;

public interface IClientBulkService
{
    Task<BulkImportResult> ImportAsync(Stream content, string fileName, CancellationToken ct = default);
    string GetCsvTemplate();
}

/// <summary>
/// Carga masiva de clientes desde .xlsx o .csv (solo CAJERO). Misma mecánica que la de usuarios:
/// validador del alta individual por fila, duplicados en el archivo y contra la BD, resumen por fila.
/// </summary>
public sealed class ClientBulkService(
    ITabularFileReader reader,
    IClientRepository clients,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IValidator<CreateClientRequest> validator,
    ILogger<ClientBulkService> logger) : IClientBulkService
{
    public static readonly string[] Columns = ["names", "lastnames", "identification", "email", "phonenumber", "address", "referenceaddress"];

    public string GetCsvTemplate() =>
        string.Join(',', Columns) + "\n" +
        "María José,Andrade Vera,0912345678,maria.andrade@correo.com,0991234567,Av. 9 de Octubre 123 y Boyacá,Frente al parque Centenario\n" +
        "Carlos,Mendoza Ruiz,0923456789001,carlos.mendoza@correo.com,0987654321,Cdla. Kennedy Norte Mz 5 Villa 8,Junto a la farmacia Cruz Azul\n";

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
        var candidates = new List<(int Row, CreateClientRequest Request)>();
        var seen = new Dictionary<string, int>();

        foreach (var row in rows)
        {
            var request = new CreateClientRequest(row.Get("names"), row.Get("lastnames"), row.Get("identification"),
                row.Get("email"), row.Get("phonenumber"), row.Get("address"), row.Get("referenceaddress"));

            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                errors.Add(new BulkImportError(row.RowNumber, string.Join(" ", validation.Errors.Select(e => e.ErrorMessage).Distinct())));
                continue;
            }
            if (seen.TryGetValue(request.Identification, out var firstRow))
            {
                errors.Add(new BulkImportError(row.RowNumber, $"La identificación está repetida en el archivo (fila {firstRow})."));
                continue;
            }
            seen[request.Identification] = row.RowNumber;
            candidates.Add((row.RowNumber, request));
        }

        var existing = await clients.GetExistingIdentificationsAsync(candidates.Select(c => c.Request.Identification).ToList(), ct);
        var inserted = 0;
        foreach (var (rowNumber, r) in candidates)
        {
            if (existing.Contains(r.Identification))
            {
                errors.Add(new BulkImportError(rowNumber, ClientService.DuplicatedIdentification));
                continue;
            }
            clients.Add(Client.Create(r.Names, r.Lastnames, r.Identification, r.Email, r.PhoneNumber, r.Address, r.ReferenceAddress));
            inserted++;
        }
        if (inserted > 0) await unitOfWork.SaveChangesAsync(ct);

        var sorted = errors.OrderBy(e => e.Row).ToList();
        logger.LogInformation("Carga masiva de clientes '{Archivo}' por {Usuario}: {Total} filas, {Insertados} insertados, {Errores} con errores",
            fileName, currentUser.Username, rows.Count, inserted, sorted.Count);
        if (sorted.Count > 0)
            logger.LogWarning("Carga masiva de clientes '{Archivo}': filas rechazadas {Filas}", fileName, string.Join(", ", sorted.Select(e => e.Row)));

        return new BulkImportResult(rows.Count, inserted, sorted);
    }
}
