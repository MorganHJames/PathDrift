using PathDriftBlazor.Models;

namespace PathDriftBlazor.Services;

/// <summary>
/// Holds the points received from importers and notifies listeners when they change.
/// An interface so the gRPC handler can be tested with a fake, and storage can change later.
/// </summary>
public interface IPathStore
{
    /// <summary>Raised after points change. May be raised on any thread.</summary>
    event Action? Changed;

    /// <summary>All stored points, ordered by path then index.</summary>
    IReadOnlyList<ReceivedPoint> GetPoints();

    /// <summary>
    /// Stores the given points, replacing any existing points for the same path IDs,
    /// so re-importing a file does not create duplicates.
    /// </summary>
    void ReplacePaths(IReadOnlyCollection<ReceivedPoint> points);
}
