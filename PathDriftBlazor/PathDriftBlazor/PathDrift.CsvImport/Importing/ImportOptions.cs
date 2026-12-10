using System.ComponentModel.DataAnnotations;

namespace PathDrift.CsvImport.Importing;

/// <summary>
/// Settings for importing path drift files, bound from the "Import" configuration section.
/// </summary>
public sealed class ImportOptions
{
    public const string SectionName = "Import";

    /// <summary>Folder scanned for *.csv files. Relative paths resolve against the app's folder.</summary>
    [Required]
    public string DataDirectory { get; set; } = "Data";

    /// <summary>How many times the startup import tries before giving up.</summary>
    [Range(1, 20)]
    public int MaxAttempts { get; set; } = 6;

    /// <summary>Wait before the first retry. Doubles after each failed attempt.</summary>
    public TimeSpan InitialRetryDelay { get; set; } = TimeSpan.FromSeconds(1);
}
