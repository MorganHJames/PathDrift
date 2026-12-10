namespace PathDrift.CsvImport.Models;

/// <summary>
/// One row of a path drift file, as read by this service.
/// Positions are in millimetres, rotations in degrees.
/// </summary>
public sealed record PathPointRow(
    string PathId, int Index,
    double X, double Y, double Z,
    double Rx, double Ry, double Rz);
