using CajaIsp.Domain.Entities;

namespace CajaIsp.Domain.Repositories;

/// <summary>Filtro del listado de clientes. <c>Text</c>: nombres, apellidos, identificación o correo (parcial).</summary>
public sealed record ClientFilter(int Skip, int Take, string? Text, bool? IsActive);

public interface IClientRepository
{
    Task<Client?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Client?> GetByIdentificationAsync(string identification, CancellationToken ct = default);
    Task<(IReadOnlyList<Client> Items, int Total)> SearchAsync(ClientFilter filter, CancellationToken ct = default);
    Task<bool> IdentificationExistsAsync(string identification, CancellationToken ct = default);

    /// <summary>Identificaciones de la lista que ya existen (carga masiva: una sola consulta).</summary>
    Task<IReadOnlySet<string>> GetExistingIdentificationsAsync(IReadOnlyCollection<string> identifications, CancellationToken ct = default);

    void Add(Client client);
}
