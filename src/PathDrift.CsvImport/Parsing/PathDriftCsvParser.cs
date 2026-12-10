using System.Globalization;
using System.Runtime.CompilerServices;

using PathDrift.CsvImport.Models;

namespace PathDrift.CsvImport.Parsing;

/// <summary>
/// Parses path drift CSV data one line at a time, so large files are never held in memory.
/// </summary>
/// <remarks>
/// Columns are located by header name, so column order and extra columns (such as the
/// uncertainty values) do not matter. Values must not contain commas or quotes: the brief's
/// format has none, and full CSV quoting would need a third-party library or much more code.
/// </remarks>
public sealed class PathDriftCsvParser
{
    private const char Separator = ',';

    private static readonly string[] RequiredColumns = ["ID", "Index", "X", "Y", "Z", "Rx", "Ry", "Rz"];

    public async IAsyncEnumerable<PathPointRow> ParseAsync(
        TextReader reader,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var header = await reader.ReadLineAsync(cancellationToken)
            ?? throw new CsvFormatException("File is empty; expected a header row.", lineNumber: 1);
        var columns = MapColumns(header);

        var lineNumber = 1;
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            lineNumber++;

            // Tolerate blank lines, such as a trailing newline at the end of the file.
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            yield return ParseRow(line, columns, lineNumber);
        }
    }

    private static ColumnMap MapColumns(string header)
    {
        var names = header.Split(Separator);
        var positionByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < names.Length; i++)
        {
            positionByName.TryAdd(names[i].Trim(), i);
        }

        var missing = RequiredColumns.Where(column => !positionByName.ContainsKey(column)).ToList();
        if (missing.Count > 0)
        {
            throw new CsvFormatException(
                $"Header is missing required column(s): {string.Join(", ", missing)}.", lineNumber: 1);
        }

        return new ColumnMap(
            PathId: positionByName["ID"], Index: positionByName["Index"],
            X: positionByName["X"], Y: positionByName["Y"], Z: positionByName["Z"],
            Rx: positionByName["Rx"], Ry: positionByName["Ry"], Rz: positionByName["Rz"],
            FieldCount: names.Length);
    }

    private static PathPointRow ParseRow(string line, ColumnMap columns, int lineNumber)
    {
        var fields = line.Split(Separator);
        if (fields.Length != columns.FieldCount)
        {
            throw new CsvFormatException(
                $"Expected {columns.FieldCount} fields but found {fields.Length}.", lineNumber);
        }

        var pathId = fields[columns.PathId].Trim();
        if (pathId.Length == 0)
        {
            throw new CsvFormatException("ID is empty.", lineNumber);
        }

        var index = ParseInt(fields[columns.Index], "Index", lineNumber);
        if (index < 0)
        {
            throw new CsvFormatException($"Index must be 0 or greater but was {index}.", lineNumber);
        }

        return new PathPointRow(
            pathId,
            index,
            ParseDouble(fields[columns.X], "X", lineNumber),
            ParseDouble(fields[columns.Y], "Y", lineNumber),
            ParseDouble(fields[columns.Z], "Z", lineNumber),
            ParseDouble(fields[columns.Rx], "Rx", lineNumber),
            ParseDouble(fields[columns.Ry], "Ry", lineNumber),
            ParseDouble(fields[columns.Rz], "Rz", lineNumber));
    }

    // Invariant culture because the file always uses '.' for decimals, whatever the machine's
    // locale. With the current culture, a German machine would reject or misread "1.5".
    private static double ParseDouble(string value, string column, int lineNumber) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
            && double.IsFinite(result)
            ? result
            : throw new CsvFormatException($"{column} value '{value}' is not a valid number.", lineNumber);

    private static int ParseInt(string value, string column, int lineNumber) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)
            ? result
            : throw new CsvFormatException($"{column} value '{value}' is not a valid whole number.", lineNumber);

    private sealed record ColumnMap(
        int PathId, int Index, int X, int Y, int Z, int Rx, int Ry, int Rz, int FieldCount);
}
