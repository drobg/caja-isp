using CajaIsp.Domain.Common;
using CajaIsp.Domain.Rules;

namespace CajaIsp.Domain.Entities;

/// <summary>Tabla <c>client</c>. Se registra una sola vez (identificación única).</summary>
public class Client : AuditableEntity
{
    public string Names { get; private set; } = null!;
    public string Lastnames { get; private set; } = null!;
    public string Identification { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string PhoneNumber { get; private set; } = null!;
    public string Address { get; private set; } = null!;
    public string ReferenceAddress { get; private set; } = null!;
    public bool IsActive { get; private set; }

    private Client() { }

    public static Client Create(string names, string lastnames, string identification, string email,
        string phoneNumber, string address, string referenceAddress)
    {
        if (!DomainRules.IsValidIdentification(identification)) throw new DomainException(DomainRules.Messages.IdentificationFormat);
        var client = new Client { Identification = identification.Trim(), IsActive = true };
        client.Update(names, lastnames, email, phoneNumber, address, referenceAddress);
        return client;
    }

    /// <summary>Actualiza datos de contacto. La identificación no cambia (es la clave de negocio).</summary>
    public void Update(string names, string lastnames, string email, string phoneNumber, string address, string referenceAddress)
    {
        if (string.IsNullOrWhiteSpace(names) || names.Length > 50) throw new DomainException("Los nombres son obligatorios (máx. 50).");
        if (string.IsNullOrWhiteSpace(lastnames) || lastnames.Length > 50) throw new DomainException("Los apellidos son obligatorios (máx. 50).");
        if (!DomainRules.IsValidEmail(email)) throw new DomainException(DomainRules.Messages.EmailFormat);
        if (!DomainRules.IsValidPhone(phoneNumber)) throw new DomainException(DomainRules.Messages.PhoneFormat);
        if (!DomainRules.IsValidAddress(address)) throw new DomainException(DomainRules.Messages.AddressLength);
        if (!DomainRules.IsValidAddress(referenceAddress)) throw new DomainException(DomainRules.Messages.ReferenceLength);
        Names = names.Trim();
        Lastnames = lastnames.Trim();
        Email = email.Trim();
        PhoneNumber = phoneNumber;
        Address = address.Trim();
        ReferenceAddress = referenceAddress.Trim();
    }

    public void SetActive(bool active) => IsActive = active;
}
