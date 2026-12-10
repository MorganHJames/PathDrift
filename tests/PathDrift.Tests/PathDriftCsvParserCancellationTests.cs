using PathDrift.CsvImport.Parsing;

namespace PathDrift.Tests;

[TestClass]
public sealed class PathDriftCsvParserCancellationTests
{
    [TestMethod]
    public async Task ParseAsync_StopsReadingWhenCancelledMidFile()
    {
        const string csv =
            "ID,Index,X,Y,Z,Rx,Ry,Rz\n" +
            "Path_2,0,1,2,3,4,5,6\n" +
            "Path_2,1,1,2,3,4,5,6\n" +
            "Path_2,2,1,2,3,4,5,6\n";
        var parser = new PathDriftCsvParser();
        using var reader = new StringReader(csv);
        using var cancellation = new CancellationTokenSource();
        var rowsRead = 0;

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
        {
            await foreach (var row in parser.ParseAsync(reader, cancellation.Token))
            {
                rowsRead++;

                // Cancel after the first row, as an app shutdown would part way through an import.
                cancellation.Cancel();
            }
        });

        // Proves the parser stopped promptly rather than reading the rest of the file.
        Assert.AreEqual(1, rowsRead);
    }
}
