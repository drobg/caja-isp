using CajaIsp.Domain.Entities;

namespace CajaIsp.Domain.Repositories;

public sealed record ContractFilter(int Skip, int Take, int? ClientId, string? ClientIdentification, string? StatusId);

public interface IContractRepository
{
    /// <summary>Contrato con cliente, servicio (y equipos), estado y forma de pago.</summary>
    Task<Contract?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<(IReadOnlyList<Contract> Items, int Total)> SearchAsync(ContractFilter filter, CancellationToken ct = default);

    /// <summary>true si el cliente tiene algún contrato vigente (VIG o REN), opcionalmente de un servicio concreto.</summary>
    Task<bool> HasCurrentContractAsync(int clientId, int? serviceId = null, CancellationToken ct = default);

    Task<IReadOnlyList<Payment>> GetPaymentsAsync(int contractId, CancellationToken ct = default);

    void Add(Contract contract);
    void AddPayment(Payment payment);
}

/// <summary>Catálogos de solo lectura usados por los procesos de caja.</summary>
public interface ICatalogRepository
{
    Task<IReadOnlyList<Service>> GetServicesAsync(CancellationToken ct = default);
    Task<Service?> GetServiceAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<PaymentMethod>> GetPaymentMethodsAsync(CancellationToken ct = default);
    Task<bool> PaymentMethodExistsAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<AttentionType>> GetAttentionTypesAsync(CancellationToken ct = default);
    Task<bool> AttentionTypeExistsAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<ContractStatus>> GetContractStatusesAsync(CancellationToken ct = default);

    // Mantenimiento de servicios (ADMIN).
    Task<bool> ServiceNameExistsAsync(string name, int? excludeId = null, CancellationToken ct = default);

    /// <summary>true si algún contrato vigente (VIG o REN) usa el servicio.</summary>
    Task<bool> ServiceHasCurrentContractsAsync(int serviceId, CancellationToken ct = default);

    void AddService(Service service);
}
