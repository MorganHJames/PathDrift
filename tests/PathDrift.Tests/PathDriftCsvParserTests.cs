using System.Globalization;

using PathDrift.CsvImport.Models;
using PathDrift.CsvImport.Parsing;

namespace PathDrift.Tests;

[TestClass]
public sealed class PathDriftCsvParserTests
{
    private const string Header = "ID,Index,X,Y,Z,Rx,Ry,Rz,Ux,Uy,Uz,UTranslation,URx,URy,URz";

    private readonly PathDriftCsvParser _parser = new();

    [TestMethod]
    public async Task ParseAsync_ValidRows_ReturnsEveryPointWithItsValues()
    {
        var csv = $"""
            {Header}
            Path_2,0,-308.3428217,-104.3258526,614.7202431,1.470218752,2.290488904,-91.87757768,0,0,0,0,0,0,0
            Path_2,1,-308.0137229,-103.9577603,614.7686343,1.401117506,2.224189435,-91.91257536,0,0,0,0,0,0,0
            """;

        var points = await ParseAllAsync(csv);

        Assert.AreEqual(2, points.Count);
        Assert.AreEqual(
            new PathPointRow("Path_2", 0, -308.3428217, -104.3258526, 614.7202431, 1.470218752, 2.290488904, -91.87757768),
            points[0]);
        Assert.AreEqual(1, points[1].Index);
    }

    [TestMethod]
    public async Task ParseAsync_ColumnsInAnyOrder_MapsByHeaderName()
    {
        var csv = """
            Rz,Ry,Rx,Z,Y,X,Index,ID
            3,2,1,30,20,10,5,Path_A
            """;

        var points = await ParseAllAsync(csv);

        Assert.AreEqual(new PathPointRow("Path_A", 5, 10, 20, 30, 1, 2, 3), points.Single());
    }

    [TestMethod]
    public async Task ParseAsync_BlankLines_AreSkipped()
    {
        var csv = $"{Header}\n\nPath_2,0,1,2,3,4,5,6,0,0,0,0,0,0,0\n\n";

        var points = await ParseAllAsync(csv);

        Assert.AreEqual(1, points.Count);
    }

    [TestMethod]
    public async Task ParseAsync_MissingRequiredColumn_ThrowsNamingTheColumn()
    {
        var csv = "ID,Index,X,Y,Z,Rx,Ry\nPath_2,0,1,2,3,4,5";

        var exception = await Assert.ThrowsExactlyAsync<CsvFormatException>(() => ParseAllAsync(csv));

        Assert.AreEqual(1, exception.LineNumber);
        StringAssert.Contains(exception.Message, "Rz");
    }

    [TestMethod]
    public async Task ParseAsync_InvalidNumber_ThrowsWithLineNumberAndColumn()
    {
        var csv = $"""
            {Header}
            Path_2,0,1,2,3,4,5,6,0,0,0,0,0,0,0
            Path_2,1,abc,2,3,4,5,6,0,0,0,0,0,0,0
            """;

        var exception = await Assert.ThrowsExactlyAsync<CsvFormatException>(() => ParseAllAsync(csv));

        Assert.AreEqual(3, exception.LineNumber);
        StringAssert.Contains(exception.Message, "X value 'abc'");
    }

    [TestMethod]
    public async Task ParseAsync_WrongNumberOfFields_Throws()
    {
        var csv = $"{Header}\nPath_2,0,1,2";

        var exception = await Assert.ThrowsExactlyAsync<CsvFormatException>(() => ParseAllAsync(csv));

        Assert.AreEqual(2, exception.LineNumber);
    }

    [TestMethod]
    public async Task ParseAsync_EmptyInput_Throws()
    {
        await Assert.ThrowsExactlyAsync<CsvFormatException>(() => ParseAllAsync(string.Empty));
    }

    [TestMethod]
    public async Task ParseAsync_MachineUsesCommaDecimals_StillParsesDotDecimals()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            var points = await ParseAllAsync($"{Header}\nPath_2,0,1.5,2,3,4,5,6,0,0,0,0,0,0,0");

            Assert.AreEqual(1.5, points.Single().X);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [TestMethod]
    public async Task ParseAsync_Cancelled_StopsReading()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => ParseAllAsync($"{Header}\nPath_2,0,1,2,3,4,5,6,0,0,0,0,0,0,0", cancellation.Token));
    }

    private async Task<List<PathPointRow>> ParseAllAsync(string csv, CancellationToken cancellationToken = default)
    {
        using var reader = new StringReader(csv);
        var points = new List<PathPointRow>();
        await foreach (var point in _parser.ParseAsync(reader, cancellationToken))
        {
            points.Add(point);
        }

        return points;
    }
}
