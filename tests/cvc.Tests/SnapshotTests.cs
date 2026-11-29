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
        var firstId = File.ReadAllText(".cvc/HEAD");

        ExpectSuccess("save", "second");
        var secondId = File.ReadAllText(".cvc/HEAD");
        Assert.NotEqual(firstId, secondId);
        using var snapshot = JsonDocument.Parse(File.ReadAllText($".cvc/snapshots/{secondId}.json"));
        Assert.Equal(firstId, snapshot.RootElement.GetProperty("parent").GetString());
    }

    [Fact]
    public void LogPrintsWhenThereAreNoSnapshots()
    {
        ExpectSuccess("log");
        Assert.Equal($"No snapshots yet.{Environment.NewLine}", _output.ToString());
    }

    private static void ExpectSuccess(params string[] args) => Assert.Equal(0, Program.Main(args));

    public void Dispose()
    {
        Console.SetOut(_originalOutput);
        Directory.SetCurrentDirectory(_originalDirectory);
        _output.Dispose();
        Directory.Delete(_testDirectory, recursive: true);
    }
}
