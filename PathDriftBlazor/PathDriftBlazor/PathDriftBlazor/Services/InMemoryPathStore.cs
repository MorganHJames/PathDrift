using PathDriftBlazor.Models;

namespace PathDriftBlazor.Services;

/// <summary>
/// Thread-safe in-memory store. Points are lost on restart, which is acceptable for this exercise.
/// </summary>
public sealed class InMemoryPathStore : IPathStore
{
    // gRPC calls and Blazor circuits run on different threads, so all access is locked.
    private readonly Lock _gate = new();
    private readonly SortedDictionary<string, IReadOnlyList<ReceivedPoint>> _paths = new(StringComparer.Ordinal);

    public event Action? Changed;

    public IReadOnlyList<ReceivedPoint> GetPoints()
    {
        lock (_gate)
        {
            // Copy so callers can enumerate safely while another import is writing.
            return _paths.Values.SelectMany(path => path).ToList();
        }
    }

    public void ReplacePaths(IReadOnlyCollection<ReceivedPoint> points)
    {
        if (points.Count == 0)
        {
            return;
        }

        lock (_gate)
        {
            foreach (var path in points.GroupBy(point => point.PathId))
            {
                _paths[path.Key] = path.OrderBy(point => point.Index).ToList();
            }
        }

        // Raised outside the lock so a slow subscriber can never block other imports.
        Changed?.Invoke();
    }
}
