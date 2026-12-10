using System.ComponentModel.DataAnnotations;

namespace PathDrift.CsvImport.Importing;

/// <summary>
/// Where the viewer service receives points, bound from the "Receiver" configuration section.
/// </summary>
public sealed class ReceiverOptions
{
    public const string SectionName = "Receiver";

    /// <summary>gRPC address of the viewer service, e.g. https://localhost:7120.</summary>
    [Required, Url]
    public string Address { get; set; } = string.Empty;
}
