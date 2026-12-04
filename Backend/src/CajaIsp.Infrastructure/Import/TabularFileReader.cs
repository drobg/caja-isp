using System.Globalization;
using System.Text;
using CajaIsp.Application.Common.Import;
using CajaIsp.Domain.Common;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;

namespace CajaIsp.Infrastructure.Import;

/// <summary>
/// Lee la primera hoja de un .xlsx (ClosedXML) o un .csv (CsvHelper). La primera fila es la cabecera;
/// los nombres de columna no distinguen mayúsculas. Las filas totalmente vacías se ignoran.
/// </summary>
public sealed class TabularFileReader : ITabularFileReader
{
    public async Task<IReadOnlyList<TabularRow>> ReadAsync(Stream content, string fileName, CancellationToken ct = default)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!BulkImportLimits.AllowedExtensions.Contains(extension))
            throw new DomainException("Formato no soportado. Use un archivo .xlsx o .csv.");

        // ClosedXML necesita un stream con Seek; el de la petición HTTP no lo tiene.
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        buffer.Position = 0;

        try
        {
            return extension == ".xlsx" ? ReadXlsx(buffer) : ReadCsv(buffer);
        }
        catch (DomainException) { throw; }
        // ClosedXML/OpenXML lanzan tipos variados ante un archivo dañado (InvalidDataException, FileFormatException,
        // OpenXmlPackageException...): cualquier fallo de lectura es un archivo inválido (400), no un error interno.
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new DomainException($"No se pudo leer el archivo '{fileName}': verifique que sea un {extension} válido.");
        }
    }

    private static List<TabularRow> ReadXlsx(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheets.FirstOrDefault() ?? throw new DomainException("El archivo Excel no tiene hojas.");
        var range = sheet.RangeUsed();
        if (range is null) return [];

        var headerRow = range.FirstRow();
        var headers = headerRow.Cells().Select(c => c.GetString().Trim().ToLowerInvariant()).ToList();
        EnsureHeaders(headers);

        var rows = new List<TabularRow>();
        foreach (var row in range.RowsUsed().Skip(1))
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < headers.Count; i++)
            {
                if (headers[i].Length == 0) continue;
                // GetFormattedString conserva ceros a la izquierda de celdas con formato texto (identificación, teléfono).
                values[headers[i]] = row.Cell(i + 1).GetFormattedString().Trim();
            }
            if (values.Values.All(string.IsNullOrWhiteSpace)) continue;
            rows.Add(new TabularRow(row.RowNumber(), values));
        }
        return rows;
    }

    private static List<TabularRow> ReadCsv(Stream stream)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            DetectDelimiter = true,                 // ',' o ';' (Excel en español exporta con ';')
            DetectDelimiterValues = [",", ";"],
            TrimOptions = TrimOptions.Trim,
            BadDataFound = null,
            MissingFieldFound = null,
            IgnoreBlankLines = true,
        };
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        using var csv = new CsvReader(reader, config);

        if (!csv.Read() || !csv.ReadHeader()) return [];
        var headers = (csv.HeaderRecord ?? []).Select(h => h.Trim().ToLowerInvariant()).ToList();
        EnsureHeaders(headers);

        var rows = new List<TabularRow>();
        while (csv.Read())
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < headers.Count; i++)
            {
                if (headers[i].Length == 0) continue;
                values[headers[i]] = csv.TryGetField<string>(i, out var v) ? v?.Trim() ?? string.Empty : string.Empty;
            }
            if (values.Values.All(string.IsNullOrWhiteSpace)) continue;
            rows.Add(new TabularRow(csv.Parser.Row, values));
        }
        return rows;
    }

    private static void EnsureHeaders(List<string> headers)
    {
        if (headers.All(string.IsNullOrWhiteSpace))
            throw new DomainException("El archivo no tiene fila de cabecera.");
        var repeated = headers.Where(h => h.Length > 0).GroupBy(h => h).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (repeated.Count > 0)
            throw new DomainException($"Columnas repetidas en la cabecera: {string.Join(", ", repeated)}.");
    }
}
