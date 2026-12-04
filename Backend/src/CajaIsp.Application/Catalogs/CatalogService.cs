using CajaIsp.Domain.Common;
using CajaIsp.Domain.Repositories;

namespace CajaIsp.Application.Catalogs;

public record ServiceResponse(int Id, string Name, string Description, int SpeedMbps, decimal Price, IReadOnlyList<string> Devices);

/// <summary>Elemento de catálogo genérico (formas de pago, tipos de atención, estados de contrato).</summary>
public record CatalogItemResponse(string Id, string Description);

public interface ICatalogService
{
    Task<IReadOnlyList<ServiceResponse>> GetServicesAsync(CancellationToken ct = default);
    Task<ServiceResponse> GetServiceAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<CatalogItemResponse>> GetPaymentMethodsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CatalogItemResponse>> GetAttentionTypesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CatalogItemResponse>> GetContractStatusesAsync(CancellationToken ct = default);
}

/// <summary>Catálogos de solo lectura para los combos del frontend (contratación, turnos, filtros).</summary>
public sealed class CatalogService(ICatalogRepository catalogs) : ICatalogService
{
    public async Task<IReadOnlyList<ServiceResponse>> GetServicesAsync(CancellationToken ct = default) =>
        (await catalogs.GetServicesAsync(ct)).Select(ToResponse).ToList();

    public async Task<ServiceResponse> GetServiceAsync(int id, CancellationToken ct = default) =>
        ToResponse(await catalogs.GetServiceAsync(id, ct) ?? throw new NotFoundException("Servicio", id));

    public async Task<IReadOnlyList<CatalogItemResponse>> GetPaymentMethodsAsync(CancellationToken ct = default) =>
        (await catalogs.GetPaymentMethodsAsync(ct)).Select(p => new CatalogItemResponse(p.Id.ToString(), p.Description)).ToList();

    public async Task<IReadOnlyList<CatalogItemResponse>> GetAttentionTypesAsync(CancellationToken ct = default) =>
        (await catalogs.GetAttentionTypesAsync(ct)).Select(a => new CatalogItemResponse(a.Id, a.Description)).ToList();

    public async Task<IReadOnlyList<CatalogItemResponse>> GetContractStatusesAsync(CancellationToken ct = default) =>
        (await catalogs.GetContractStatusesAsync(ct)).Select(s => new CatalogItemResponse(s.Id, s.Description)).ToList();

    private static ServiceResponse ToResponse(Domain.Entities.Service s) =>
        new(s.Id, s.Name, s.Description, s.SpeedMbps, s.Price, s.Devices.Select(d => d.Name).ToList());
}
