namespace PathDrift.Viewer.Plotting;

/// <summary>A position in screen space, inside the plot's SVG viewBox.</summary>
public readonly record struct PlotPoint(double X, double Y);

/// <summary>Projected points plus the data bounds they came from, for axis labels.</summary>
public sealed record PlotLayout(
    IReadOnlyList<PlotPoint> Points, double MinX, double MaxX, double MinY, double MaxY);

/// <summary>
/// Maps data coordinates (e.g. millimetres) onto a fixed-size SVG canvas.
/// Kept free of Blazor so the maths can be unit tested on its own.
/// </summary>
public static class PlotProjection
{
    // Smallest data span used for scaling, so a single point or a perfectly straight
    // line does not divide by zero.
    private const double MinimumSpan = 1e-9;

    public static PlotLayout Fit(
        IReadOnlyList<(double X, double Y)> points, double width, double height, double padding)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegative(padding);

        if (points.Count == 0)
        {
            return new PlotLayout([], 0, 0, 0, 0);
        }

        var minX = points.Min(point => point.X);
        var maxX = points.Max(point => point.X);
        var minY = points.Min(point => point.Y);
        var maxY = points.Max(point => point.Y);

        var spanX = Math.Max(maxX - minX, MinimumSpan);
        var spanY = Math.Max(maxY - minY, MinimumSpan);

        // One scale for both axes: stretching them independently would distort the shape
        // of the drift, which is exactly what the plot is for.
        var scale = Math.Min((width - 2 * padding) / spanX, (height - 2 * padding) / spanY);

        var midX = (minX + maxX) / 2;
        var midY = (minY + maxY) / 2;

        var projected = points
            .Select(point => new PlotPoint(
                width / 2 + (point.X - midX) * scale,
                // SVG's y axis points down the screen; subtract so +Y is up, as on a normal graph.
                height / 2 - (point.Y - midY) * scale))
            .ToList();

        return new PlotLayout(projected, minX, maxX, minY, maxY);
    }
}
