using System.Text;
using CajaIsp.Application.Clients;
using CajaIsp.Application.Common;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using CajaIsp.Infrastructure.Import;
using Microsoft.Extensions.Logging.Abstractions;

namespace CajaIsp.Tests.Application;

public class ClientBulkServiceTests
{
    private const string Header = "names;lastnames;identification;email;phonenumber;address;referenceaddress\n";
    private const string Address = "Av. 9 de Octubre 123 y Boyacá";
    private const string Reference = "Frente al parque Centenario";

    [Fact]
    public async Task Inserta_validos_y_reporta_invalidos_y_duplicados_por_fila()
    {
        var repo = new FakeClientRepository(existing: ["0999999999"]);
        var service = new ClientBulkService(new TabularFileReader(), repo, new FakeUnitOfWork(), new FakeCurrentUser(),
            new CreateClientRequestValidator(), NullLogger<ClientBulkService>.Instance);
        var csv = new MemoryStream(Encoding.UTF8.GetBytes(Header +
            $"Ana;Pérez;0912345678;ana@correo.com;0991234567;{Address};{Reference}\n" +     // fila 2 ok
            $"Luis;Torres;0912345678;luis@correo.com;0991234568;{Address};{Reference}\n" +  // fila 3 repetida en el archivo
            $"Eva;Ríos;0999999999;eva@correo.com;0991234569;{Address};{Reference}\n" +      // fila 4 ya existe en BD
            $"Juan;Vera;123;juan@correo.com;0812345678;corta;{Reference}\n"));                // fila 5 inválida

        var result = await service.ImportAsync(csv, "clientes.csv");

        Assert.Equal(4, result.Total);
        Assert.Equal(1, result.Inserted);
        Assert.Equal("0912345678", Assert.Single(repo.Added).Identification);
        Assert.Equal(new[] { 3, 4, 5 }, result.Errors.Select(e => e.Row));
        Assert.Contains("fila 2", result.Errors[0].Message);
        Assert.Contains("Ya existe", result.Errors[1].Message);
        Assert.Contains("09", result.Errors[2].Message);
    }

    private sealed class FakeClientRepository(string[] existing) : IClientRepository
    {
        public List<Client> Added { get; } = [];
        public void Add(Client client) => Added.Add(client);

        public Task<IReadOnlySet<string>> GetExistingIdentificationsAsync(IReadOnlyCollection<string> identifications, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlySet<string>>(identifications.Where(existing.Contains).ToHashSet());

        public Task<Client?> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Client?> GetByIdentificationAsync(string identification, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<(IReadOnlyList<Client> Items, int Total)> SearchAsync(ClientFilter filter, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> IdentificationExistsAsync(string identification, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(1);
    }

    private sealed class FakeCurrentUser : ICurrentUser
    {
        public int? UserId => 3;
        public string? Username => "cajero01";
        public string? Role => Roles.Cajero;
        public int? CashId => 1;
        public bool IsAuthenticated => true;
    }
}
