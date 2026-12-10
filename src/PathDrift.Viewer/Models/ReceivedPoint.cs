namespace PathDrift.Viewer.Models;

/// <summary>
/// A validated path point as the UI sees it. Unlike the protobuf message,
/// nothing here can be null, so the rest of the app never has to check.
/// </summary>
/// <param name="SourceName">File the point came from, e.g. "run1.csv".</param>
/// <param name="X">Position along X, in millimetres (likewise Y and Z).</param>
/// <param name="Rx">Rotation about X, in degrees (likewise Ry and Rz).</param>
public sealed record ReceivedPoint(
    string SourceName, string PathId, int Index,
    double X, double Y, double Z,
    double Rx, double Ry, double Rz);
