using CajaIsp.Application.Common;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using CajaIsp.Domain.Rules;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CajaIsp.Application.Clients;

public interface IClientService
{
    Task<PagedResult<ClientResponse>> SearchAsync(ClientQuery query, CancellationToken ct = default);
    Task<ClientResponse> GetAsync(int id, CancellationToken ct = default);
    Task<ClientResponse> GetByIdentificationAsync(string identification, CancellationToken ct = default);
    Task<ClientResponse> CreateAsync(CreateClientRequest request, CancellationToken ct = default);
    Task<ClientResponse> UpdateAsync(int id, UpdateClientRequest request, CancellationToken ct = default);
    Task<ClientResponse> ChangeStatusAsync(int id, ChangeClientStatusRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

/// <summary>Mantenimiento de clientes (solo CAJERO). Un cliente se registra una sola vez: identificación única.</summary>
public sealed class ClientService(
    IClientRepository clients,
    IContractRepository contracts,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IValidator<CreateClientRequest> createValidator,
    IValidator<UpdateClientRequest> updateValidator,
    ILogger<ClientService> logger) : IClientService
{
    public const string DuplicatedIdentification = "Ya existe un cliente registrado con esa identificación.";

    public async Task<PagedResult<ClientResponse>> SearchAsync(ClientQuery query, CancellationToken ct = default)
    {
        var page = new PageQuery(query.Page, query.PageSize, query.Search);
        var (items, total) = await clients.SearchAsync(new ClientFilter(page.Skip, page.SafePageSize, page.Search, query.IsActive), ct);
        return new PagedResult<ClientResponse>(items.Select(c => c.ToResponse()).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<ClientResponse> GetAsync(int id, CancellationToken ct = default) =>
        (await GetClientAsync(id, ct)).ToResponse();

    /// <summary>Búsqueda exacta por identificación (el cajero consulta si el cliente ya existe antes de registrarlo).</summary>
    public async Task<ClientResponse> GetByIdentificationAsync(string identification, CancellationToken ct = default)
    {
        var value = identification.Trim();
        if (!DomainRules.IsValidIdentification(value)) throw new DomainException(DomainRules.Messages.IdentificationFormat);
        var client = await clients.GetByIdentificationAsync(value, ct)
            ?? throw new NotFoundException("Cliente", value);
        return client.ToResponse();
    }

    public async Task<ClientResponse> CreateAsync(CreateClientRequest request, CancellationToken ct = default)
    {
        var client = await RegisterAsync(request, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return client.ToResponse();
    }

    /// <summary>Valida y agrega el cliente sin guardar.</summary>
    private async Task<Client> RegisterAsync(CreateClientRequest request, CancellationToken ct)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        if (await clients.IdentificationExistsAsync(request.Identification.Trim(), ct))
            throw new DomainException(DuplicatedIdentification, isConflict: true);

        var client = Client.Create(request.Names, request.Lastnames, request.Identification, request.Email,
            request.PhoneNumber, request.Address, request.ReferenceAddress);
        clients.Add(client);
        return client;
    }

    public async Task<ClientResponse> UpdateAsync(int id, UpdateClientRequest request, CancellationToken ct = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);
        var client = await GetClientAsync(id, ct);
        client.Update(request.Names, request.Lastnames, request.Email, request.PhoneNumber, request.Address, request.ReferenceAddress);
        await unitOfWork.SaveChangesAsync(ct);
        return client.ToResponse();
    }

    /// <summary>Activa o desactiva. No se puede desactivar un cliente con contratos vigentes.</summary>
    public async Task<ClientResponse> ChangeStatusAsync(int id, ChangeClientStatusRequest request, CancellationToken ct = default)
    {
        var client = await GetClientAsync(id, ct);
        if (client.IsActive == request.IsActive) return client.ToResponse();
        if (!request.IsActive && await contracts.HasCurrentContractAsync(id, null, ct))
            throw new DomainException("No se puede desactivar el cliente: tiene contratos vigentes. Cancélelos primero.", isConflict: true);

        client.SetActive(request.IsActive);
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Cliente {Identificacion} (Id={ClientId}) {Accion} por {Usuario}",
            client.Identification, client.Id, request.IsActive ? "activado" : "desactivado", currentUser.Username);
        return client.ToResponse();
    }

    /// <summary>Eliminación lógica. No se permite con contratos vigentes.</summary>
    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var client = await GetClientAsync(id, ct);
        if (await contracts.HasCurrentContractAsync(id, null, ct))
            throw new DomainException("No se puede eliminar el cliente: tiene contratos vigentes. Cancélelos primero.", isConflict: true);
        client.SoftDelete();
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<Client> GetClientAsync(int id, CancellationToken ct) =>
        await clients.GetByIdAsync(id, ct) ?? throw new NotFoundException("Cliente", id);
}
