using System.Security.Cryptography;
using CajaIsp.Domain;
using CajaIsp.Domain.Entities;
using CajaIsp.Infrastructure.Security;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CajaIsp.Tests.Security;

public class JwtTests
{
    private static JwtOptions NewOptions() => new()
    {
        SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
        EncryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        Issuer = "CajaIsp.Api",
        Audience = "CajaIsp.Frontend",
        ExpirationMinutes = 60,
    };

    private static User NewUser() => User.CreateSeed("cajero01", "Carlos", "Cajero", "cajero01@cajaisp.local", "h",
        "0900000003", "h", "bcrypt", Roles.CajeroId, DateTime.UtcNow);

    [Fact]
    public async Task Token_es_jwe_y_sus_claims_solo_se_leen_con_la_clave()
    {
        var options = NewOptions();
        var generator = new JwtTokenGenerator(Microsoft.Extensions.Options.Options.Create(options), TimeProvider.System);

        var (token, expires) = generator.Generate(NewUser(), Roles.Cajero, cashId: 1);

        Assert.Equal(5, token.Split('.').Length); // JWE compacto: header.key.iv.ciphertext.tag
        Assert.DoesNotContain("cajero01", token);
        Assert.True(expires > DateTime.UtcNow);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, options.CreateValidationParameters());
        Assert.True(result.IsValid, result.Exception?.Message);
        Assert.Equal("cajero01", result.ClaimsIdentity.FindFirst(JwtClaimNames.Username)?.Value);
        Assert.Equal(Roles.Cajero, result.ClaimsIdentity.FindFirst(JwtClaimNames.Role)?.Value);
        Assert.Equal("1", result.ClaimsIdentity.FindFirst(JwtClaimNames.CashId)?.Value);
    }

    [Fact]
    public async Task Token_no_valida_con_otra_clave_de_cifrado()
    {
        var options = NewOptions();
        var generator = new JwtTokenGenerator(Microsoft.Extensions.Options.Options.Create(options), TimeProvider.System);
        var (token, _) = generator.Generate(NewUser(), Roles.Cajero, cashId: null);

        var other = NewOptions();
        other.SigningKey = options.SigningKey; // misma firma, distinta clave de cifrado
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, other.CreateValidationParameters());
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Opciones_rechazan_claves_cortas()
    {
        var options = NewOptions();
        options.SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        Assert.False(options.IsValid(out var error));
        Assert.Contains("SigningKey", error);
    }

    [Fact]
    public void Reset_de_contrasena_desbloquea_y_reinicia_intentos()
    {
        var user = NewUser();
        user.RegisterFailedLogin();
        user.RegisterFailedLogin();
        Assert.True(user.RegisterFailedLogin());
        user.SetResetToken("hash", DateTime.UtcNow.AddMinutes(30));

        user.ResetPassword("nuevo-hash");

        Assert.Equal(UserStatuses.Active, user.StatusId);
        Assert.Equal(0, user.FailedAttempts);
        Assert.Null(user.ResetTokenHash);
        Assert.Equal("nuevo-hash", user.PasswordHash);
    }

    [Fact]
    public void Reset_no_reactiva_usuarios_inactivos()
    {
        var user = NewUser();
        user.ChangeStatus(UserStatuses.Inactive);
        user.ResetPassword("nuevo-hash");
        Assert.Equal(UserStatuses.Inactive, user.StatusId);
    }
}
