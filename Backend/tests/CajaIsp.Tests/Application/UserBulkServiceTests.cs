using System.Text;
using CajaIsp.Application.Common;
using CajaIsp.Application.Common.Security;
using CajaIsp.Application.Users;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using CajaIsp.Infrastructure.Import;
using Microsoft.Extensions.Logging.Abstractions;

namespace CajaIsp.Tests.Application;

public class UserBulkServiceTests
{
    private const string Header = "username,password,names,lastnames,email,identification,role\n";

    private static (UserBulkService Service, FakeUserRepository Repo) NewService(params string[] existingUsernames)
    {
        var repo = new FakeUserRepository(existingUsernames.Select(u => u.ToUpperInvariant()).ToHashSet());
        var service = new UserBulkService(new TabularFileReader(), repo, new FakeUnitOfWork(), new FakePasswordHasher(),
            new FakeDataHasher(), new FakeCurrentUser(), new CreateUserRequestValidator(), TimeProvider.System,
            NullLogger<UserBulkService>.Instance);
        return (service, repo);
    }

    private static MemoryStream Csv(string body) => new(Encoding.UTF8.GetBytes(Header + body));

    [Fact]
    public async Task Inserta_filas_validas_y_reporta_las_invalidas_con_su_numero_de_fila()
    {
        var (service, repo) = NewService();
        var csv = Csv(
            "cajero10,Cajero1234,Ana,Pérez,ana@test.com,0912345678,CAJERO\n" +     // fila 2 ok
            "abc,corta,Luis,Torres,luis@test.com,0923456789,CAJERO\n" +             // fila 3 username y clave inválidos
            "gestor10,Gestor1234,Eva,Ríos,eva@test.com,0934567890,ADMIN\n" +        // fila 4 rol no permitido
            "gestor11,Gestor1234,Eva,Ríos,eva2@test.com,0945678901,gestor\n");      // fila 5 ok (rol en minúsculas)

        var result = await service.ImportAsync(csv, "usuarios.csv");

        Assert.Equal(4, result.Total);
        Assert.Equal(2, result.Inserted);
        Assert.Equal(new[] { 3, 4 }, result.Errors.Select(e => e.Row));
        Assert.Contains("8 y 20", result.Errors[0].Message);
        Assert.Contains("GESTOR o CAJERO", result.Errors[1].Message);
        Assert.All(repo.Added, u => Assert.Equal(UserStatuses.Active, u.StatusId)); // creados por ADMIN
    }

    [Fact]
    public async Task Detecta_duplicados_en_el_archivo_y_en_la_base()
    {
        var (service, repo) = NewService("cajero01");
        var csv = Csv(
            "cajero01,Cajero1234,Ana,Pérez,ana@test.com,0912345678,CAJERO\n" +      // fila 2: ya existe en BD
            "cajero20,Cajero1234,Luis,Torres,luis@test.com,0923456789,CAJERO\n" +   // fila 3 ok
            "cajero21,Cajero1234,Eva,Ríos,LUIS@test.com,0934567890,CAJERO\n");      // fila 4: correo repetido (fila 3)

        var result = await service.ImportAsync(csv, "usuarios.csv");

        Assert.Equal(1, result.Inserted);
        Assert.Equal("cajero20", Assert.Single(repo.Added).Username);
        Assert.Contains("ya existe", result.Errors.Single(e => e.Row == 2).Message);
        Assert.Contains("fila 3", result.Errors.Single(e => e.Row == 4).Message);
    }

    [Fact]
    public async Task Rechaza_archivo_sin_columnas_obligatorias()
    {
        var (service, _) = NewService();
        var csv = new MemoryStream(Encoding.UTF8.GetBytes("username,password\ncajero10,Cajero1234\n"));
        var ex = await Assert.ThrowsAsync<DomainException>(() => service.ImportAsync(csv, "usuarios.csv"));
        Assert.Contains("names", ex.Message);
    }

    // ---- fakes mínimos ----

    private sealed class FakeUserRepository(HashSet<string> existingUsernames) : IUserRepository
    {
        public List<User> Added { get; } = [];
        public void Add(User user) => Added.Add(user);

        public Task<ExistingUserKeys> GetExistingKeysAsync(IReadOnlyCollection<string> usernamesNormalized,
            IReadOnlyCollection<string> emailHashes, IReadOnlyCollection<string> identificationHashes, CancellationToken ct = default) =>
            Task.FromResult(new ExistingUserKeys(usernamesNormalized.Where(existingUsernames.Contains).ToHashSet(),
                new HashSet<string>(), new HashSet<string>()));

        public Task<User?> GetByUsernameAsync(string u, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<User?> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<User?> GetByEmailHashAsync(string h, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<User?> GetByResetTokenHashAsync(string h, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> HasActiveSessionAsync(int id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<(IReadOnlyList<User> Items, int Total)> SearchAsync(UserFilter f, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> UsernameExistsAsync(string u, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> EmailHashExistsAsync(string h, int? e = null, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> IdentificationHashExistsAsync(string h, int? e = null, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyDictionary<int, string>> GetUsernamesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(1);
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => "hash:" + password;
        public bool Verify(string password, string passwordHash) => passwordHash == "hash:" + password;
    }

    private sealed class FakeDataHasher : ISensitiveDataHasher
    {
        public string HashEmail(string email) => "e:" + email.Trim().ToLowerInvariant();
        public string HashIdentification(string identification) => "i:" + identification.Trim();
        public string HashToken(string token) => "t:" + token;
    }

    private sealed class FakeCurrentUser : ICurrentUser
    {
        public int? UserId => 1;
        public string? Username => "admin001";
        public string? Role => Roles.Admin;
        public int? CashId => null;
        public bool IsAuthenticated => true;
    }
}
