using CajaIsp.Domain.Common;

namespace CajaIsp.Domain.Entities;

/// <summary>Tabla <c>service</c>: plan de internet con sus equipos (<c>device</c>).</summary>
public class Service : AuditableEntity
{
    private readonly List<Device> _devices = [];

    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public int SpeedMbps { get; private set; }
    public decimal Price { get; private set; }
    public IReadOnlyCollection<Device> Devices => _devices;

    private Service() { }

    public static Service Create(string name, string description, int speedMbps, decimal price)
    {
        var service = new Service();
        service.Update(name, description, speedMbps, price);
        return service;
    }

    public void Update(string name, string description, int speedMbps, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100) throw new DomainException("El nombre del servicio es obligatorio (máx. 100).");
        if (string.IsNullOrWhiteSpace(description) || description.Length > 150) throw new DomainException("La descripción del servicio es obligatoria (máx. 150).");
        if (speedMbps <= 0) throw new DomainException("La velocidad debe ser mayor a 0 Mbps.");
        if (price <= 0) throw new DomainException("El precio debe ser mayor a 0.");
        Name = name.Trim();
        Description = description.Trim();
        SpeedMbps = speedMbps;
        Price = decimal.Round(price, 2);
    }

    public void AddDevice(string deviceName)
    {
        if (string.IsNullOrWhiteSpace(deviceName) || deviceName.Length > 50) throw new DomainException("El nombre del equipo es obligatorio (máx. 50).");
        _devices.Add(new Device(deviceName.Trim()));
    }
}

/// <summary>Tabla <c>device</c>: equipo incluido en el servicio.</summary>
public class Device : AuditableEntity
{
    public string Name { get; private set; } = null!;
    public int ServiceId { get; private set; }

    private Device() { }
    internal Device(string name) { Name = name; }
}
