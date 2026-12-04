using CajaIsp.Application.Cashes;
using CajaIsp.Application.Clients;
using CajaIsp.Application.Common;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CajaIsp.Application.Contracts;

public interface IContractService
{
    Task<PagedResult<ContractResponse>> SearchAsync(ContractQuery query, CancellationToken ct = default);
    Task<ContractResponse> GetAsync(int id, CancellationToken ct = default);
    Task<ContractResponse> CreateAsync(CreateContractRequest request, CancellationToken ct = default);
    Task<ContractResponse> ChangeServiceAsync(int id, ChangeServiceRequest request, CancellationToken ct = default);
    Task<ContractResponse> ChangePaymentMethodAsync(int id, ChangePaymentMethodRequest request, CancellationToken ct = default);
    Task<ContractResponse> CancelAsync(int id, CancellationToken ct = default);
    Task<PaymentResponse> RegisterPaymentAsync(int id, RegisterPaymentRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<PaymentResponse>> GetPaymentsAsync(int id, CancellationToken ct = default);
}

/// <summary>
/// Procesos de caja sobre contratos: contratar, pagar, cambiar servicio, cambiar forma de pago y cancelar.
/// Todas las operaciones de escritura exigen que el cajero tenga una caja abierta.
/// </summary>
public sealed class ContractService(
    IContractRepository contracts,
    IClientRepository clients,
    ICatalogRepository catalogs,
    IUnitOfWork unitOfWork,
    ICashierGuard cashierGuard,
    ICurrentUser currentUser,
    IValidator<CreateContractRequest> createValidator,
    IValidator<ChangeServiceRequest> changeServiceValidator,
    IValidator<ChangePaymentMethodRequest> changePaymentValidator,
    IValidator<RegisterPaymentRequest> paymentValidator,
    TimeProvider time,
    ILogger<ContractService> logger) : IContractService
{
    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public async Task<PagedResult<ContractResponse>> SearchAsync(ContractQuery query, CancellationToken ct = default)
    {
        var page = new PageQuery(query.Page, query.PageSize);
        var status = string.IsNullOrWhiteSpace(query.Status) ? null : query.Status.Trim().ToUpperInvariant();
        var identification = string.IsNullOrWhiteSpace(query.Identification) ? null : query.Identification.Trim();
        var (items, total) = await contracts.SearchAsync(
            new ContractFilter(page.Skip, page.SafePageSize, query.ClientId, identification, status), ct);
        return new PagedResult<ContractResponse>(items.Select(c => c.ToResponse()).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<ContractResponse> GetAsync(int id, CancellationToken ct = default) =>
        (await GetContractAsync(id, ct)).ToResponse();

    /// <summary>Contratar servicio. Si el cliente es nuevo se registra en la misma operación (un solo SaveChanges).</summary>
    public async Task<ContractResponse> CreateAsync(CreateContractRequest request, CancellationToken ct = default)
    {
        var session = await cashierGuard.RequireOpenCashAsync(ct);
        await createValidator.ValidateAndThrowAsync(request, ct);

        var service = await catalogs.GetServiceAsync(request.ServiceId, ct) ?? throw new NotFoundException("Servicio", request.ServiceId);
        await EnsurePaymentMethodAsync(request.PaymentMethodId, ct);

        Client client;
        if (request.ClientId is { } clientId)
        {
            client = await clients.GetByIdAsync(clientId, ct) ?? throw new NotFoundException("Cliente", clientId);
            if (await contracts.HasCurrentContractAsync(client.Id, service.Id, ct))
                throw new DomainException($"El cliente ya tiene un contrato vigente del servicio '{service.Name}'.", isConflict: true);
        }
        else
        {
            var data = request.Client!;
            if (await clients.IdentificationExistsAsync(data.Identification.Trim(), ct))
                throw new DomainException($"{ClientService.DuplicatedIdentification} Búsquelo por identificación y contrate con su clientId.", isConflict: true);
            client = Client.Create(data.Names, data.Lastnames, data.Identification, data.Email, data.PhoneNumber, data.Address, data.ReferenceAddress);
            clients.Add(client);
        }

        var now = Now;
        var contract = Contract.Create(client, service.Id, request.PaymentMethodId, now, now.AddMonths(request.Months));
        contracts.Add(contract);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Contrato {ContractId} creado para el cliente {Identificacion}: servicio {Servicio}, {Meses} meses, caja {CashId}, cajero {Cajero}",
            contract.Id, client.Identification, service.Name, request.Months, session.CashId, currentUser.Username);
        return await GetAsync(contract.Id, ct);
    }

    /// <summary>Cambio de servicio: el contrato actual pasa a SUS y se crea uno nuevo en REN con la misma fecha fin.</summary>
    public async Task<ContractResponse> ChangeServiceAsync(int id, ChangeServiceRequest request, CancellationToken ct = default)
    {
        var session = await cashierGuard.RequireOpenCashAsync(ct);
        await changeServiceValidator.ValidateAndThrowAsync(request, ct);
        var contract = await GetContractAsync(id, ct);
        var service = await catalogs.GetServiceAsync(request.ServiceId, ct) ?? throw new NotFoundException("Servicio", request.ServiceId);

        var renewal = contract.ChangeService(service.Id, Now);
        contracts.Add(renewal);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Cambio de servicio: contrato {ContractId} ({ServicioAnterior}) sustituido por {NuevoId} ({ServicioNuevo}) hasta {Fin:yyyy-MM-dd}, caja {CashId}, cajero {Cajero}",
            contract.Id, contract.Service?.Name, renewal.Id, service.Name, renewal.EndDate, session.CashId, currentUser.Username);
        return await GetAsync(renewal.Id, ct);
    }

    public async Task<ContractResponse> ChangePaymentMethodAsync(int id, ChangePaymentMethodRequest request, CancellationToken ct = default)
    {
        var session = await cashierGuard.RequireOpenCashAsync(ct);
        await changePaymentValidator.ValidateAndThrowAsync(request, ct);
        var contract = await GetContractAsync(id, ct);
        await EnsurePaymentMethodAsync(request.PaymentMethodId, ct);

        var previous = contract.PaymentMethod?.Description ?? contract.PaymentMethodId.ToString();
        contract.ChangePaymentMethod(request.PaymentMethodId);
        await unitOfWork.SaveChangesAsync(ct);

        var updated = await GetContractAsync(id, ct);
        logger.LogInformation("Cambio de forma de pago del contrato {ContractId}: {Anterior} → {Nueva}, caja {CashId}, cajero {Cajero}",
            id, previous, updated.PaymentMethod?.Description, session.CashId, currentUser.Username);
        return updated.ToResponse();
    }

    /// <summary>Cancelación: estado CAN y fecha fin = ahora.</summary>
    public async Task<ContractResponse> CancelAsync(int id, CancellationToken ct = default)
    {
        var session = await cashierGuard.RequireOpenCashAsync(ct);
        var contract = await GetContractAsync(id, ct);
        contract.Cancel(Now);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Contrato {ContractId} del cliente {Identificacion} cancelado, caja {CashId}, cajero {Cajero}",
            id, contract.Client?.Identification, session.CashId, currentUser.Username);
        return await GetAsync(id, ct);
    }

    public async Task<PaymentResponse> RegisterPaymentAsync(int id, RegisterPaymentRequest request, CancellationToken ct = default)
    {
        var session = await cashierGuard.RequireOpenCashAsync(ct);
        await paymentValidator.ValidateAndThrowAsync(request, ct);
        var contract = await GetContractAsync(id, ct);

        var payment = Payment.Register(contract, request.Amount ?? contract.Service!.Price, Now);
        contracts.AddPayment(payment);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Pago {PaymentId} de {Monto} registrado al contrato {ContractId} (cliente {Identificacion}), caja {CashId}, cajero {Cajero}",
            payment.Id, payment.Amount, id, contract.Client?.Identification, session.CashId, currentUser.Username);
        return payment.ToResponse();
    }

    public async Task<IReadOnlyList<PaymentResponse>> GetPaymentsAsync(int id, CancellationToken ct = default)
    {
        await GetContractAsync(id, ct);
        return (await contracts.GetPaymentsAsync(id, ct)).Select(p => p.ToResponse()).ToList();
    }

    private async Task<Contract> GetContractAsync(int id, CancellationToken ct) =>
        await contracts.GetByIdAsync(id, ct) ?? throw new NotFoundException("Contrato", id);

    private async Task EnsurePaymentMethodAsync(int id, CancellationToken ct)
    {
        if (!await catalogs.PaymentMethodExistsAsync(id, ct)) throw new NotFoundException("Forma de pago", id);
    }
}
