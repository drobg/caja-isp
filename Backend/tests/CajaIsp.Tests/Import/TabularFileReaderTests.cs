using System.Text;
using CajaIsp.Domain.Common;
using CajaIsp.Infrastructure.Import;
using ClosedXML.Excel;

namespace CajaIsp.Tests.Import;

public class TabularFileReaderTests
{
    private readonly TabularFileReader _reader = new();

    private static MemoryStream Csv(string text) => new(Encoding.UTF8.GetBytes(text));

    [Theory]
    [InlineData(',')]
    [InlineData(';')]
    public async Task Lee_csv_con_coma_o_punto_y_coma(char separator)
    {
        var text = $"Username{separator}Identification{separator}Names\n" +
                   $"cajero10{separator}0912345678{separator}Ana María\n" +
                   $"{separator}{separator}\n" + // fila vacía: se ignora
                   $"gestor10{separator}0923456789{separator}Luis\n";

        var rows = await _reader.ReadAsync(Csv(text), "usuarios.csv");

        Assert.Equal(2, rows.Count);
        Assert.Equal("cajero10", rows[0].Get("username")); // cabecera sin distinguir mayúsculas
        Assert.Equal("0912345678", rows[0].Get("identification"));
        Assert.Equal("Ana María", rows[0].Get("names"));
        Assert.Equal(2, rows[0].RowNumber);
        Assert.Equal(4, rows[1].RowNumber); // número de fila real del archivo
    }

    [Fact]
    public async Task Lee_xlsx_conservando_ceros_a_la_izquierda()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Usuarios");
        sheet.Cell(1, 1).Value = "username";
        sheet.Cell(1, 2).Value = "identification";
        sheet.Cell(2, 1).Value = "cajero10";
        sheet.Cell(2, 2).Value = "0912345678"; // texto: Excel no debe perder el 0 inicial
        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var rows = await _reader.ReadAsync(stream, "usuarios.xlsx");

        var row = Assert.Single(rows);
        Assert.Equal("cajero10", row.Get("username"));
        Assert.Equal("0912345678", row.Get("identification"));
    }

    [Fact]
    public async Task Rechaza_extension_no_soportada() =>
        await Assert.ThrowsAsync<DomainException>(() => _reader.ReadAsync(Csv("a,b\n1,2"), "usuarios.txt"));

    [Fact]
    public async Task Rechaza_xlsx_corrupto() =>
        await Assert.ThrowsAsync<DomainException>(() => _reader.ReadAsync(Csv("esto no es un excel"), "usuarios.xlsx"));

    [Fact]
    public async Task Rechaza_cabeceras_repetidas() =>
        await Assert.ThrowsAsync<DomainException>(() => _reader.ReadAsync(Csv("email,email\na@b.com,c@d.com"), "u.csv"));
}
