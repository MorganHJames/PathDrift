using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using PathDrift.CsvImport.Importing;
using PathDrift.CsvImport.Parsing;
using PathDrift.Tests.Support;

namespace PathDrift.Tests;

/// <summary>
/// End-to-end: the real importer reads real files and streams them to the real viewer, in memory.
/// </summary>
[TestClass]
public sealed class PathImporterTests
{
    private const string Header = "ID,Index,X,Y,Z,Rx,Ry,Rz";

    private DirectoryInfo _dataDirectory = null!;

    [TestInitialize]
    public void CreateDataDirectory() => _dataDirectory = Directory.CreateTempSubdirectory("pathdrift-tests-");

    [TestCleanup]
    public void DeleteDataDirectory() => _dataDirectory.Delete(recursive: true);

    [TestMethod]
    public async Task ImportAllAsync_TwoFiles_DeliversEveryPointFromEachFile()
    {
        WriteCsv("run1.csv", "Path_2,0,1,2,3,4,5,6", "Path_2,1,1,2,3,4,5,6");
        WriteCsv("run2.csv", "Path_2,0,1,2,3,4,5,6");
        using var host = new ViewerHost();

        var results = await CreateImporter(host).ImportAllAsync(CancellationToken.None);

        CollectionAssert.AreEqual(
            new[] { new FileImportResult("run1.csv", 2), new FileImportResult("run2.csv", 1) },
            results.ToArray());
        Assert.AreEqual(2, host.Store.GetPaths().Count);
    }

    [TestMethod]
    public async Task ImportAllAsync_BadFile_IsReportedAndOtherFilesStillImport()
    {
        WriteCsv("bad.csv", "Path_9,0,1,2,not-a-number,4,5,6");
        WriteCsv("good.csv", "Path_2,0,1,2,3,4,5,6");
        using var host = new ViewerHost();

        var results = await CreateImporter(host).ImportAllAsync(CancellationToken.None);

        var bad = results.Single(result => result.FileName == "bad.csv");
        Assert.AreEqual(0, bad.PointsSent);
        StringAssert.Contains(bad.Error ?? string.Empty, "Line 2");
        Assert.AreEqual(1, results.Single(result => result.FileName == "good.csv").PointsSent);
        Assert.AreEqual("good.csv", host.Store.GetPaths().Single().Key.SourceName);
    }

    [TestMethod]
    public async Task ImportAllAsync_MissingDirectory_ThrowsAClearError()
    {
        using var host = new ViewerHost();
        var importer = CreateImporter(host, Path.Combine(_dataDirectory.FullName, "does-not-exist"));

        await Assert.ThrowsExactlyAsync<DirectoryNotFoundException>(
            () => importer.ImportAllAsync(CancellationToken.None));
    }

    private PathImporter CreateImporter(ViewerHost host, string? dataDirectory = null) => new(
        host.Client,
        new PathDriftCsvParser(),
        Options.Create(new ImportOptions { DataDirectory = dataDirectory ?? _dataDirectory.FullName }),
        new FakeHostEnvironment(),
        NullLogger<PathImporter>.Instance);

    private void WriteCsv(string fileName, params string[] rows) =>
        File.WriteAllLines(Path.Combine(_dataDirectory.FullName, fileName), [Header, .. rows]);
}
