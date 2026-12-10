using PathDrift.Viewer.Models;

namespace PathDrift.Viewer.Services;

/// <summary>
/// Holds the paths received from importers and notifies listeners when they change.
/// An interface so the gRPC handler can be tested with a fake, and storage can change later.
/// </summary>
public interface IPathStore
{
    /// <summary>Raised after paths change. May be raised on any thread.</summary>
    event Action? Changed;

    /// <summary>All stored paths, ordered by source name then path ID.</summary>
    IReadOnlyList<StoredPath> GetPaths();

    /// <summary>
    /// Stores the points from one source, replacing everything previously received from it,
    /// so re-importing a file updates it rather than duplicating it.
    /// </summary>
    void ReplaceSource(string sourceName, IReadOnlyCollection<ReceivedPoint> points);
}
