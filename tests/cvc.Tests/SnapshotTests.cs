using System.Text.Json;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace cvc.Tests;

public class SnapshotTests : IDisposable
{
    private readonly string _originalDirectory = Directory.GetCurrentDirectory();
    private readonly TextWriter _originalOutput = Console.Out;
    private readonly string _testDirectory = Directory.CreateTempSubdirectory("cvc-tests-").FullName;
    private readonly StringWriter _output = new();

    public SnapshotTests()
    {
        Directory.SetCurrentDirectory(_testDirectory);
        Directory.CreateDirectory(".cvc");
        Console.SetOut(_output);
    }

    [Fact]
    public void LogPrintsSavedMessage()
    {
        ExpectSuccess("save", "first", "snapshot");
        _output.GetStringBuilder().Clear();

        ExpectSuccess("log");
        Assert.EndsWith($" first snapshot{Environment.NewLine}", _output.ToString());
    }

    [Fact]
    public void SecondSaveLinksToFirstSnapshot()
    {
        ExpectSuccess("save", "first");
        var firstId = Tip("main");

        ExpectSuccess("save", "second");
        var secondId = Tip("main");
        Assert.NotEqual(firstId, secondId);
        Assert.Equal(new[] { firstId }, Parents(secondId));
    }

    [Fact]
    public void LogPrintsWhenThereAreNoSnapshots()
    {
        ExpectSuccess("log");
        Assert.Equal($"No snapshots yet.{Environment.NewLine}", _output.ToString());
    }

    [Fact]
    public void BranchAndCheckoutKeepTipsIndependent()
    {
        ExpectSuccess("save", "first");
        var firstId = Tip("main");
        ExpectSuccess("branch", "feature");
        Assert.Equal(firstId, Tip("feature"));
        ExpectSuccess("checkout", "feature");
        Assert.Equal("refs/heads/feature", File.ReadAllText(".cvc/HEAD").Trim());
        ExpectSuccess("save", "feature change");
        Assert.NotEqual(firstId, Tip("feature"));
        Assert.Equal(firstId, Tip("main"));
    }

    [Fact]
    public void BranchRejectsNameWithSpace()
    {
        ExpectFailure("branch", "bad name");
        Assert.Contains("Invalid branch name.", _output.ToString());
    }

    [Fact]
    public void CheckoutRejectsMissingBranch()
    {
        ExpectFailure("checkout", "missing");
        Assert.Contains("No branch named missing.", _output.ToString());
    }

    [Fact]
    public void ComparePrintsUniqueSnapshotsUnderEachHeading()
    {
        ExpectSuccess("save", "shared");
        ExpectSuccess("branch", "feature");
        ExpectSuccess("save", "main-only");
        var mainId = Tip("main");
        ExpectSuccess("checkout", "feature");
        ExpectSuccess("save", "feature-only");
        var featureId = Tip("feature");
        _output.GetStringBuilder().Clear();
        ExpectSuccess("compare", "main", "feature");
        var lines = _output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, lines.Length);
        Assert.Equal("Only in main:", lines[0]);
        Assert.StartsWith(mainId + " ", lines[1]);
        Assert.EndsWith(" main-only", lines[1]);
        Assert.Equal("Only in feature:", lines[2]);
        Assert.StartsWith(featureId + " ", lines[3]);
        Assert.EndsWith(" feature-only", lines[3]);
    }

    [Fact]
    public void CombineCreatesTwoParentsAndMovesCurrentBranch()
    {
        ExpectSuccess("save", "shared");
        ExpectSuccess("branch", "feature");
        var otherId = Tip("feature");
        ExpectSuccess("save", "main change");
        var currentId = Tip("main");
        ExpectSuccess("combine", "feature");
        var combinedId = Tip("main");
        Assert.NotEqual(currentId, combinedId);
        using var snapshot = JsonDocument.Parse(File.ReadAllText($".cvc/snapshots/{combinedId}.json"));
        Assert.Equal(new[] { currentId, otherId }, Parents(combinedId));
        Assert.Equal("combine feature", snapshot.RootElement.GetProperty("message").GetString());
        Assert.Equal(otherId, Tip("feature"));
    }

    private static string[] Parents(string id)
    {
        using var snapshot = JsonDocument.Parse(File.ReadAllText($".cvc/snapshots/{id}.json"));
        return snapshot.RootElement.GetProperty("parents").EnumerateArray().Select(parent => parent.GetString()!).ToArray();
    }

    private static void ExpectFailure(params string[] args) => Assert.Equal(1, Program.Main(args));

    private static string Tip(string name) => File.ReadAllText($".cvc/refs/heads/{name}").Trim();

    private static void ExpectSuccess(params string[] args) => Assert.Equal(0, Program.Main(args));

    public void Dispose()
    {
        Console.SetOut(_originalOutput);
        Directory.SetCurrentDirectory(_originalDirectory);
        _output.Dispose();
        Directory.Delete(_testDirectory, recursive: true);
    }
}
