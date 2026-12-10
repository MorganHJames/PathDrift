namespace PathDrift.CsvImport.Parsing;

/// <summary>
/// Thrown when path drift CSV data cannot be parsed. Carries the line number so the
/// problem can be found in the file without guesswork.
/// </summary>
public sealed class CsvFormatException(string message, int lineNumber, Exception? innerException = null)
    : Exception($"Line {lineNumber}: {message}", innerException)
{
    public int LineNumber { get; } = lineNumber;
}
