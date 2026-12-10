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

    /// <summary>
    /// Deadline for sending one file. Without one, a receiver that hangs would block the import forever.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:10:00")]
    public TimeSpan CallTimeout { get; set; } = TimeSpan.FromSeconds(30);
}
