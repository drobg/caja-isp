namespace CajaIsp.Application.Common.Import;

/// <summary>Fila leída de un .xlsx/.csv. <c>RowNumber</c> es la fila real del archivo (la cabecera es la 1).</summary>
public sealed record TabularRow(int RowNumber, IReadOnlyDictionary<string, string> Values)
{
    /// <summary>Valor de la columna (cabeceras sin distinguir mayúsculas), recortado; vacío si no existe.</summary>
    public string Get(string column) => Values.TryGetValue(column, out var v) ? v.Trim() : string.Empty;
}

/// <summary>Lee archivos .xlsx (ClosedXML) y .csv (CsvHelper, separador ',' o ';').</summary>
public interface ITabularFileReader
{
    /// <summary>Lanza <see cref="Domain.Common.DomainException"/> si el formato no es soportado o el archivo es inválido.</summary>
    Task<IReadOnlyList<TabularRow>> ReadAsync(Stream content, string fileName, CancellationToken ct = default);
}

/// <summary>Resultado de una carga masiva.</summary>
public sealed record BulkImportResult(int Total, int Inserted, IReadOnlyList<BulkImportError> Errors);

public sealed record BulkImportError(int Row, string Message);

public static class BulkImportLimits
{
    public const long MaxFileBytes = 5 * 1024 * 1024;
    public const int MaxRows = 500;
    public static readonly string[] AllowedExtensions = [".xlsx", ".csv"];
}
