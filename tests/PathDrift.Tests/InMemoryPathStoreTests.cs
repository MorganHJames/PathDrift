using PathDrift.Viewer.Models;
using PathDrift.Viewer.Services;

namespace PathDrift.Tests;

[TestClass]
public sealed class InMemoryPathStoreTests
{
    private readonly InMemoryPathStore _store = new();

    [TestMethod]
    public void ReplaceSource_GroupsPointsByPathAndOrdersThemByIndex()
    {
        _store.ReplaceSource("run1.csv", [Point("run1.csv", "B", 1), Point("run1.csv", "A", 0), Point("run1.csv", "B", 0)]);

        var paths = _store.GetPaths();

        Assert.AreEqual(2, paths.Count);
        Assert.AreEqual(new PathKey("run1.csv", "A"), paths[0].Key);
        CollectionAssert.AreEqual(new[] { 0, 1 }, paths[1].Points.Select(point => point.Index).ToArray());
    }

    [TestMethod]
    public void ReplaceSource_SameSourceAgain_ReplacesInsteadOfDuplicating()
    {
        _store.ReplaceSource("run1.csv", [Point("run1.csv", "Path_2", 0), Point("run1.csv", "Path_2", 1)]);
        _store.ReplaceSource("run1.csv", [Point("run1.csv", "Path_2", 0)]);

        Assert.AreEqual(1, _store.GetPaths().Single().Points.Count);
    }

    [TestMethod]
    public void ReplaceSource_SamePathIdInTwoFiles_KeepsBoth()
    {
        _store.ReplaceSource("run1.csv", [Point("run1.csv", "Path_2", 0)]);
        _store.ReplaceSource("run2.csv", [Point("run2.csv", "Path_2", 0)]);

        CollectionAssert.AreEqual(
            new[] { new PathKey("run1.csv", "Path_2"), new PathKey("run2.csv", "Path_2") },
            _store.GetPaths().Select(path => path.Key).ToArray());
    }

    [TestMethod]
    public void ReplaceSource_PathMissingFromNewImport_IsRemoved()
    {
        _store.ReplaceSource("run1.csv", [Point("run1.csv", "Old", 0)]);
        _store.ReplaceSource("run1.csv", [Point("run1.csv", "New", 0)]);

        Assert.AreEqual("New", _store.GetPaths().Single().Key.PathId);
    }

    [TestMethod]
    public void ReplaceSource_RaisesChanged()
    {
        var raised = 0;
        _store.Changed += () => raised++;

        _store.ReplaceSource("run1.csv", [Point("run1.csv", "Path_2", 0)]);

        Assert.AreEqual(1, raised);
    }

    private static ReceivedPoint Point(string sourceName, string pathId, int index) =>
        new(sourceName, pathId, index, 0, 0, 0, 0, 0, 0);
}
