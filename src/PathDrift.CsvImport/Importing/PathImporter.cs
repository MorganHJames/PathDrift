using Grpc.Core;

using Microsoft.Extensions.Options;

using PathDrift.Contracts.V1;
using PathDrift.CsvImport.Models;
using PathDrift.CsvImport.Parsing;

namespace PathDrift.CsvImport.Importing;

/// <summary>Outcome of importing one file.</summary>
public sealed record FileImportResult(string FileName, int PointsSent, string? Error = null);

/// <summary>
/// Reads every CSV in the configured data directory and streams its points to the receiver.
/// One gRPC call per file, so each file is accepted or rejected as a whole.
/// </summary>
public sealed class PathImporter(
    PathIngest.PathIngestClient client,
    PathDriftCsvParser parser,
    IOptions<ImportOptions> options,
    IHostEnvironment environment,
    ILogger<PathImporter> logger)
{
    public async Task<IReadOnlyList<FileImportResult>> ImportAllAsync(CancellationToken cancellationToken)
    {
        // Path.Combine keeps an absolute DataDirectory as-is and resolves a relative one.
        var directory = Path.Combine(environment.ContentRootPath, options.Value.DataDirectory);
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"Import data directory '{directory}' does not exist.");
        }

        var files = Directory.EnumerateFiles(directory, "*.csv")
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
        logger.LogInformation("Importing {FileCount} file(s) from {Directory}", files.Count, directory);

        var results = new List<FileImportResult>();
        foreach (var file in files)
        {
            results.Add(await ImportFileAsync(file, cancellationToken));
        }

        return results;
    }

    private async Task<FileImportResult> ImportFileAsync(string filePath, CancellationToken cancellationToken)
    {
        var fileName = Path.GetFileName(filePath);
        try
        {
            var sent = await SendFileAsync(filePath, fileName, cancellationToken);
            logger.LogInformation("Imported {PointCount} points from {FileName}", sent, fileName);
            return new FileImportResult(fileName, sent);
        }
        // A bad, unreadable or rejected file is reported and skipped so it cannot block the others.
        // Other RpcExceptions (such as Unavailable) are deliberately left to propagate:
        // if the receiver is down every file would fail, so the caller should retry instead.
        catch (Exception ex) when (ex is CsvFormatException or IOException
                                       or RpcException { StatusCode: StatusCode.InvalidArgument })
        {
            logger.LogError(ex, "Skipped {FileName}: {Reason}", fileName, ex.Message);
            return new FileImportResult(fileName, 0, ex.Message);
        }
    }

    private async Task<int> SendFileAsync(string filePath, string sourceName, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(filePath, new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = FileShare.Read,
            Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
        });

        // Disposing a call that has not completed cancels it, so if parsing fails partway
        // through, the receiver discards this file rather than storing half of it.
        using var call = client.SendPoints(
            deadline: DateTime.UtcNow.Add(options.Value.CallTimeout),
            cancellationToken: cancellationToken);

        var sent = 0;
        await foreach (var row in parser.ParseAsync(reader, cancellationToken))
        {
            await call.RequestStream.WriteAsync(ToMessage(row, sourceName));
            sent++;
        }

        await call.RequestStream.CompleteAsync();
        var reply = await call;

        // The brief requires every point to arrive, so check rather than assume.
        if (reply.PointsReceived != sent)
        {
            throw new InvalidOperationException(
                $"Sent {sent} points from {sourceName} but the receiver confirmed {reply.PointsReceived}.");
        }

        return sent;
    }

    private static PathPoint ToMessage(PathPointRow row, string sourceName) => new()
    {
        SourceName = sourceName,
        PathId = row.PathId,
        Index = row.Index,
        Position = new Vector3 { X = row.X, Y = row.Y, Z = row.Z },
        Rotation = new Vector3 { X = row.Rx, Y = row.Ry, Z = row.Rz },
    };
}
