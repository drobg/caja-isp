using CajaIsp.Domain.Rules;

namespace CajaIsp.Tests.Domain;

public class DomainRulesTests
{
    [Theory]
    [InlineData("cajero01", true)]
    [InlineData("abc12345", true)]
    [InlineData("usuario1234567890123", true)]   // 20
    [InlineData("abc1234", false)]               // 7: muy corto
    [InlineData("usuario12345678901234", false)] // 21: muy largo
    [InlineData("soloLetras", false)]            // sin número
    [InlineData("12345678", false)]              // sin letra
    [InlineData("cajero_01", false)]             // carácter especial
    [InlineData("cajero 01", false)]
    public void Username(string value, bool expected) => Assert.Equal(expected, DomainRules.IsValidUsername(value));

    [Theory]
    [InlineData("Admin1234", true)]
    [InlineData("admin1234", false)] // sin mayúscula
    [InlineData("AdminAdmin", false)] // sin número
    [InlineData("Ad1", false)]        // corto
    [InlineData("Abcdefghij1234567890abcdefghij1", false)] // 31
    public void Password(string value, bool expected) => Assert.Equal(expected, DomainRules.IsValidPassword(value));

    [Theory]
    [InlineData("0912345678", true)]
    [InlineData("0912345678001", true)]
    [InlineData("091234567", false)]
    [InlineData("09123456780011", false)]
    [InlineData("09123456A8", false)]
    public void Identification(string value, bool expected) => Assert.Equal(expected, DomainRules.IsValidIdentification(value));

    [Theory]
    [InlineData("0991234567", true)]
    [InlineData("099123456789", true)]
    [InlineData("0891234567", false)] // no empieza con 09
    [InlineData("099123456", false)]  // 9 dígitos
    [InlineData("09912345a7", false)]
    public void Phone(string value, bool expected) => Assert.Equal(expected, DomainRules.IsValidPhone(value));

    [Theory]
    [InlineData("Av. Principal 123 y Secundaria", true)]
    [InlineData("Corta", false)]
    public void Address(string value, bool expected) => Assert.Equal(expected, DomainRules.IsValidAddress(value));

    [Theory]
    [InlineData("AC0001", true)]
    [InlineData("PS9999", true)]
    [InlineData("ac0001", false)]
    [InlineData("AC001", false)]
    [InlineData("A00001", false)]
    public void TurnCode(string value, bool expected) => Assert.Equal(expected, DomainRules.IsValidTurnCode(value));
}
