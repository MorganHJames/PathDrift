namespace PathDrift.Viewer.Models;

/// <summary>
/// Identifies one path from one source file. The same path ID can appear in several files
/// (for example, repeated runs of the same path), so both parts are needed.
/// </summary>
public sealed record PathKey(string SourceName, string PathId);

/// <summary>The points of one path from one source, ordered by index.</summary>
public sealed record StoredPath(PathKey Key, IReadOnlyList<ReceivedPoint> Points);
