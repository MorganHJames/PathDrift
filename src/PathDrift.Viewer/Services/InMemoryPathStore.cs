using PathDrift.Viewer.Models;

namespace PathDrift.Viewer.Services;

/// <summary>
/// Thread-safe in-memory store. Points are lost on restart, which is acceptable for this exercise.
/// </summary>
public sealed class InMemoryPathStore : IPathStore
{
    // gRPC calls and Blazor circuits run on different threads, so all access is locked.
    private readonly Lock _gate = new();

    // Source name -> that source's paths. Sorted so tabs appear in a stable order.
    private readonly SortedDictionary<string, IReadOnlyList<StoredPath>> _sources =
        new(StringComparer.OrdinalIgnoreCase);

    public event Action? Changed;

    public IReadOnlyList<StoredPath> GetPaths()
    {
        lock (_gate)
        {
            // Copy so callers can enumerate safely while another import is writing.
            return _sources.Values.SelectMany(paths => paths).ToList();
        }
    }

    public void ReplaceSource(string sourceName, IReadOnlyCollection<ReceivedPoint> points)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceName);

        // Built outside the lock: only the swap itself needs to be exclusive.
        var paths = points
            .GroupBy(point => point.PathId, StringComparer.Ordinal)
            .OrderBy(path => path.Key, StringComparer.Ordinal)
            .Select(path => new StoredPath(
                new PathKey(sourceName, path.Key),
                path.OrderBy(point => point.Index).ToList()))
            .ToList();

        lock (_gate)
        {
            _sources[sourceName] = paths;
        }

        // Raised outside the lock so a slow subscriber can never block other imports.
        Changed?.Invoke();
    }
}
