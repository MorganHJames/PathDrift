using PathDrift.Viewer.Plotting;

namespace PathDrift.Tests;

[TestClass]
public sealed class PlotProjectionTests
{
    private const double Width = 200;
    private const double Height = 100;
    private const double Padding = 10;
    private const double Tolerance = 1e-6;

    [TestMethod]
    public void Fit_NoPoints_ReturnsEmptyLayout()
    {
        var layout = PlotProjection.Fit([], Width, Height, Padding);

        Assert.AreEqual(0, layout.Points.Count);
    }

    [TestMethod]
    public void Fit_HigherY_IsDrawnHigherOnScreen()
    {
        var layout = PlotProjection.Fit([(0, 0), (0, 10)], Width, Height, Padding);

        // SVG y grows downwards, so "higher" means a smaller screen Y.
        Assert.IsTrue(layout.Points[1].Y < layout.Points[0].Y);
    }

    [TestMethod]
    public void Fit_UsesTheSameScaleOnBothAxes()
    {
        // A 10 x 5 rectangle must stay twice as wide as it is tall on screen.
        var layout = PlotProjection.Fit([(0, 0), (10, 0), (10, 5)], Width, Height, Padding);

        var screenWidth = layout.Points[1].X - layout.Points[0].X;
        var screenHeight = layout.Points[1].Y - layout.Points[2].Y;
        Assert.AreEqual(2.0, screenWidth / screenHeight, Tolerance);
    }

    [TestMethod]
    public void Fit_AllPointsStayInsideThePadding()
    {
        var layout = PlotProjection.Fit([(-308.8, -105.2), (-307.6, -103.7), (-308.1, -104.4)], Width, Height, Padding);

        foreach (var point in layout.Points)
        {
            Assert.IsTrue(point.X >= Padding - Tolerance && point.X <= Width - Padding + Tolerance, $"X {point.X} outside");
            Assert.IsTrue(point.Y >= Padding - Tolerance && point.Y <= Height - Padding + Tolerance, $"Y {point.Y} outside");
        }
    }

    [TestMethod]
    public void Fit_SinglePoint_IsCentredWithoutDividingByZero()
    {
        var layout = PlotProjection.Fit([(5, 5)], Width, Height, Padding);

        Assert.AreEqual(Width / 2, layout.Points[0].X, Tolerance);
        Assert.AreEqual(Height / 2, layout.Points[0].Y, Tolerance);
    }
}
