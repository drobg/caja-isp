using CajaIsp.Domain;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using CajaIsp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CajaIsp.Infrastructure.Repositories;

public sealed class ContractRepository(CajaIspDbContext db) : IContractRepository
{
    private IQueryable<Contract> WithDetails => db.Contracts
        .Include(c => c.Client)
        .Include(c => c.Service).ThenInclude(s => s!.Devices)
        .Include(c => c.Status)
        .Include(c => c.PaymentMethod);

    public Task<Contract?> GetByIdAsync(int id, CancellationToken ct = default) =>
        WithDetails.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<(IReadOnlyList<Contract> Items, int Total)> SearchAsync(ContractFilter filter, CancellationToken ct = default)
    {
        var query = WithDetails.AsNoTracking().AsSplitQuery();
        if (filter.ClientId is { } clientId) query = query.Where(c => c.ClientId == clientId);
        if (filter.ClientIdentification is { } identification) query = query.Where(c => c.Client!.Identification == identification);
        if (filter.StatusId is { } status) query = query.Where(c => c.StatusId == status);

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(c => c.StartDate).ThenByDescending(c => c.Id)
            .Skip(filter.Skip).Take(filter.Take).ToListAsync(ct);
        return (items, total);
    }

    public Task<bool> HasCurrentContractAsync(int clientId, int? serviceId = null, CancellationToken ct = default) =>
        db.Contracts.AnyAsync(c => c.ClientId == clientId
            && (c.StatusId == ContractStatuses.Active || c.StatusId == ContractStatuses.Renewal)
            && (serviceId == null || c.ServiceId == serviceId), ct);

    public async Task<IReadOnlyList<Payment>> GetPaymentsAsync(int contractId, CancellationToken ct = default) =>
        await db.Payments.AsNoTracking().Where(p => p.ContractId == contractId)
            .OrderByDescending(p => p.PaymentDate).ToListAsync(ct);

    public void Add(Contract contract) => db.Contracts.Add(contract);
    public void AddPayment(Payment payment) => db.Payments.Add(payment);
}

public sealed class CatalogRepository(CajaIspDbContext db) : ICatalogRepository
{
    public async Task<IReadOnlyList<Service>> GetServicesAsync(CancellationToken ct = default) =>
        await db.Services.AsNoTracking().Include(s => s.Devices).OrderBy(s => s.Price).ToListAsync(ct);

    public Task<Service?> GetServiceAsync(int id, CancellationToken ct = default) =>
        db.Services.Include(s => s.Devices).FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<PaymentMethod>> GetPaymentMethodsAsync(CancellationToken ct = default) =>
        await db.PaymentMethods.AsNoTracking().OrderBy(p => p.Id).ToListAsync(ct);

    public Task<bool> PaymentMethodExistsAsync(int id, CancellationToken ct = default) =>
        db.PaymentMethods.AnyAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<AttentionType>> GetAttentionTypesAsync(CancellationToken ct = default) =>
        await db.AttentionTypes.AsNoTracking().OrderBy(a => a.Id).ToListAsync(ct);

    public Task<bool> AttentionTypeExistsAsync(string id, CancellationToken ct = default) =>
        db.AttentionTypes.AnyAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<ContractStatus>> GetContractStatusesAsync(CancellationToken ct = default) =>
        await db.ContractStatuses.AsNoTracking().OrderBy(s => s.Id).ToListAsync(ct);

    public Task<bool> ServiceNameExistsAsync(string name, int? excludeId = null, CancellationToken ct = default) =>
        db.Services.AnyAsync(s => s.Name == name && (excludeId == null || s.Id != excludeId), ct);

    public Task<bool> ServiceHasCurrentContractsAsync(int serviceId, CancellationToken ct = default) =>
        db.Contracts.AnyAsync(c => c.ServiceId == serviceId
            && (c.StatusId == ContractStatuses.Active || c.StatusId == ContractStatuses.Renewal), ct);

    public void AddService(Service service) => db.Services.Add(service);
}
