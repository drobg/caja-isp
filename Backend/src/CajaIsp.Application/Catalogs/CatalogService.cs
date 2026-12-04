using CajaIsp.Application.Common;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CajaIsp.Application.Catalogs;

public record ServiceResponse(int Id, string Name, string Description, int SpeedMbps, decimal Price, IReadOnlyList<string> Devices);

/// <summary>Alta/edición de un servicio (ADMIN). <c>Devices</c>: nombres de los equipos incluidos (al menos uno).</summary>
public record SaveServiceRequest(string Name, string Description, int SpeedMbps, decimal Price, IReadOnlyList<string> Devices);

public class SaveServiceRequestValidator : AbstractValidator<SaveServiceRequest>
{
    public SaveServiceRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("El nombre del servicio es obligatorio.")
            .MaximumLength(100).WithMessage("El nombre del servicio no puede superar 100 caracteres.");
        RuleFor(x => x.Description).NotEmpty().WithMessage("La descripción del servicio es obligatoria.")
            .MaximumLength(150).WithMessage("La descripción del servicio no puede superar 150 caracteres.");
        RuleFor(x => x.SpeedMbps).InclusiveBetween(1, 100_000).WithMessage("La velocidad debe estar entre 1 y 100000 Mbps.");
        RuleFor(x => x.Price).GreaterThan(0).WithMessage("El precio debe ser mayor a 0.")
            .LessThanOrEqualTo(99_999_999.99m).WithMessage("El precio es demasiado alto.");
        RuleFor(x => x.Devices).NotEmpty().WithMessage("El servicio debe incluir al menos un equipo.");
        RuleForEach(x => x.Devices).NotEmpty().WithMessage("El nombre del equipo es obligatorio.")
            .MaximumLength(50).WithMessage("El nombre del equipo no puede superar 50 caracteres.");
    }
}

/// <summary>Elemento de catálogo genérico (formas de pago, tipos de atención, estados de contrato).</summary>
public record CatalogItemResponse(string Id, string Description);

public interface ICatalogService
{
    Task<IReadOnlyList<ServiceResponse>> GetServicesAsync(CancellationToken ct = default);
    Task<ServiceResponse> GetServiceAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<CatalogItemResponse>> GetPaymentMethodsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CatalogItemResponse>> GetAttentionTypesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CatalogItemResponse>> GetContractStatusesAsync(CancellationToken ct = default);
    Task<ServiceResponse> CreateServiceAsync(SaveServiceRequest request, CancellationToken ct = default);
    Task<ServiceResponse> UpdateServiceAsync(int id, SaveServiceRequest request, CancellationToken ct = default);
    Task DeleteServiceAsync(int id, CancellationToken ct = default);
}

/// <summary>
/// Catálogos para los combos del frontend (contratación, turnos, filtros) y mantenimiento de servicios (ADMIN).
/// </summary>
public sealed class CatalogService(
    ICatalogRepository catalogs,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IValidator<SaveServiceRequest> serviceValidator,
    ILogger<CatalogService> logger) : ICatalogService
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

    public async Task<ServiceResponse> CreateServiceAsync(SaveServiceRequest request, CancellationToken ct = default)
    {
        await serviceValidator.ValidateAndThrowAsync(request, ct);
        if (await catalogs.ServiceNameExistsAsync(request.Name.Trim(), null, ct))
            throw new DomainException("Ya existe un servicio con ese nombre.", isConflict: true);

        var service = Service.Create(request.Name, request.Description, request.SpeedMbps, request.Price);
        service.ReplaceDevices(request.Devices);
        catalogs.AddService(service);
        await unitOfWork.SaveChangesAsync(ct);
        return await GetServiceAsync(service.Id, ct);
    }

    /// <summary>
    /// Actualiza el servicio y sus equipos. El nuevo precio aplica a los contratos vigentes desde el próximo pago
    /// (el contrato no guarda precio propio, como en el esquema del enunciado).
    /// </summary>
    public async Task<ServiceResponse> UpdateServiceAsync(int id, SaveServiceRequest request, CancellationToken ct = default)
    {
        await serviceValidator.ValidateAndThrowAsync(request, ct);
        var service = await catalogs.GetServiceAsync(id, ct) ?? throw new NotFoundException("Servicio", id);
        if (await catalogs.ServiceNameExistsAsync(request.Name.Trim(), id, ct))
            throw new DomainException("Ya existe un servicio con ese nombre.", isConflict: true);

        var previousPrice = service.Price;
        service.Update(request.Name, request.Description, request.SpeedMbps, request.Price);
        service.ReplaceDevices(request.Devices);
        await unitOfWork.SaveChangesAsync(ct);

        if (previousPrice != service.Price)
            logger.LogWarning("Precio del servicio {Servicio} (Id={ServiceId}) cambiado de {Anterior} a {Nuevo} por {Usuario}",
                service.Name, id, previousPrice, service.Price, currentUser.Username);
        return await GetServiceAsync(id, ct);
    }

    /// <summary>Eliminación lógica del servicio y sus equipos. 409 si hay contratos vigentes que lo usan.</summary>
    public async Task DeleteServiceAsync(int id, CancellationToken ct = default)
    {
        var service = await catalogs.GetServiceAsync(id, ct) ?? throw new NotFoundException("Servicio", id);
        if (await catalogs.ServiceHasCurrentContractsAsync(id, ct))
            throw new DomainException("No se puede eliminar el servicio: hay contratos vigentes que lo usan.", isConflict: true);
        service.SoftDelete();
        await unitOfWork.SaveChangesAsync(ct);
    }

    // Filtra IsDeleted: tras una edición la entidad rastreada conserva en memoria los equipos recién dados de baja.
    private static ServiceResponse ToResponse(Service s) =>
        new(s.Id, s.Name, s.Description, s.SpeedMbps, s.Price, s.Devices.Where(d => !d.IsDeleted).Select(d => d.Name).ToList());
}
