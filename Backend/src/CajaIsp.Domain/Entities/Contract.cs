using CajaIsp.Domain.Common;

namespace CajaIsp.Domain.Entities;

/// <summary>Tabla <c>contract</c>.</summary>
public class Contract : AuditableEntity
{
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public int ServiceId { get; private set; }
    public Service? Service { get; private set; }
    public string StatusId { get; private set; } = null!;
    public ContractStatus? Status { get; private set; }
    public int ClientId { get; private set; }
    public Client? Client { get; private set; }
    public int PaymentMethodId { get; private set; }
    public PaymentMethod? PaymentMethod { get; private set; }

    /// <summary>VIG o REN: el contrato está en uso y admite pagos/cambios.</summary>
    public bool IsCurrent => StatusId is ContractStatuses.Active or ContractStatuses.Renewal;

    private Contract() { }

    /// <summary>
    /// Contratación para un cliente (nuevo o existente). Recibe la entidad para que EF resuelva la FK
    /// cuando el cliente se registra en la misma operación (aún sin Id).
    /// </summary>
    public static Contract Create(Client client, int serviceId, int paymentMethodId, DateTime startDate, DateTime endDate)
    {
        if (!client.IsActive) throw new DomainException("El cliente está inactivo; actívelo antes de contratar.");
        var contract = Create(client.Id, serviceId, paymentMethodId, startDate, endDate);
        contract.Client = client;
        return contract;
    }

    public static Contract Create(int clientId, int serviceId, int paymentMethodId, DateTime startDate, DateTime endDate)
    {
        if (endDate <= startDate) throw new DomainException("La fecha fin del contrato debe ser posterior a la fecha de inicio.");
        return new Contract
        {
            ClientId = clientId,
            ServiceId = serviceId,
            PaymentMethodId = paymentMethodId,
            StartDate = startDate,
            EndDate = endDate,
            StatusId = ContractStatuses.Active,
        };
    }

    /// <summary>
    /// Cambio de servicio: este contrato pasa a SUS y se devuelve uno nuevo en REN con el nuevo servicio,
    /// la misma forma de pago y la MISMA fecha fin.
    /// </summary>
    public Contract ChangeService(int newServiceId, DateTime now)
    {
        EnsureCurrent();
        if (newServiceId == ServiceId) throw new DomainException("El nuevo servicio debe ser distinto al actual.");
        if (EndDate <= now) throw new DomainException("El contrato ya venció; no se puede cambiar el servicio.");
        StatusId = ContractStatuses.Substituted;
        return new Contract
        {
            ClientId = ClientId,
            ServiceId = newServiceId,
            PaymentMethodId = PaymentMethodId,
            StartDate = now,
            EndDate = EndDate,
            StatusId = ContractStatuses.Renewal,
        };
    }

    /// <summary>Cancelación: estado CAN y fecha fin = ahora.</summary>
    public void Cancel(DateTime now)
    {
        EnsureCurrent();
        StatusId = ContractStatuses.Cancelled;
        EndDate = now;
    }

    public void ChangePaymentMethod(int paymentMethodId)
    {
        EnsureCurrent();
        if (paymentMethodId == PaymentMethodId) throw new DomainException("La forma de pago es la misma que la actual.");
        PaymentMethodId = paymentMethodId;
    }

    private void EnsureCurrent()
    {
        if (!IsCurrent) throw new DomainException("El contrato no está vigente.");
    }
}

/// <summary>Tabla <c>payments</c>: pago de un contrato.</summary>
public class Payment : AuditableEntity
{
    public DateTime PaymentDate { get; private set; }
    public int ClientId { get; private set; }
    public Client? Client { get; private set; }
    public int ContractId { get; private set; }
    public Contract? Contract { get; private set; }
    public decimal Amount { get; private set; }

    private Payment() { }

    public static Payment Register(Contract contract, decimal amount, DateTime now)
    {
        if (!contract.IsCurrent) throw new DomainException("Solo se pueden registrar pagos de contratos vigentes.");
        if (amount <= 0) throw new DomainException("El monto del pago debe ser mayor a 0.");
        return new Payment
        {
            ClientId = contract.ClientId,
            ContractId = contract.Id,
            Amount = decimal.Round(amount, 2),
            PaymentDate = now,
        };
    }
}
