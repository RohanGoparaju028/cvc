using System.Globalization;
using System.Text.Json;
using cvc.init;

namespace cvc.snapshots;

public static class Snapshots
{
    private static readonly string StoreDirectory = Init.Folder;
    private static readonly string HeadPath = Path.Combine(StoreDirectory, "HEAD");
    private static readonly string SnapshotsDirectory = Path.Combine(StoreDirectory, "snapshots");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static int Save(string message)
    {
        if (!Directory.Exists(StoreDirectory))
        {
            Console.WriteLine("Run 'cvc init' first.");
            return 1;
        }

        Directory.CreateDirectory(SnapshotsDirectory);
        var id = Guid.NewGuid().ToString("N")[..12];
        var snapshot = new Snapshot(id, ReadHead(), DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), message);
        using (var file = File.Open(SnapshotPath(id), FileMode.CreateNew))
        {
            JsonSerializer.Serialize(file, snapshot, JsonOptions);
        }

        var nextHeadPath = Path.Combine(StoreDirectory, $"{id}.head.tmp");
        try
        {
            File.WriteAllText(nextHeadPath, id);
            File.Move(nextHeadPath, HeadPath, overwrite: true);
        }
        finally
        {
            File.Delete(nextHeadPath);
        }

        Console.WriteLine($"Saved {id}");
        return 0;
    }

    public static int Log()
    {
        if (!Directory.Exists(StoreDirectory))
        {
            Console.WriteLine("Run 'cvc init' first.");
            return 1;
        }

        var id = ReadHead();
        if (id == null)
        {
            Console.WriteLine("No snapshots yet.");
        }

        while (id != null)
        {
            var path = SnapshotPath(id);
            if (!File.Exists(path))
            {
                Console.Error.WriteLine($"Missing snapshot {id}.");
                return 1;
            }

            using var file = File.OpenRead(path);
            var snapshot = JsonSerializer.Deserialize<Snapshot>(file, JsonOptions)!;
            Console.WriteLine($"{snapshot.Id} {snapshot.Timestamp} {snapshot.Message}");
            id = snapshot.Parent;
        }

        return 0;
    }

    private static string? ReadHead()
    {
        var id = File.Exists(HeadPath) ? File.ReadAllText(HeadPath).Trim() : "";
        return id.Length == 0 ? null : id;
    }

    private static string SnapshotPath(string id) => Path.Combine(SnapshotsDirectory, $"{id}.json");

    private sealed record Snapshot(string Id, string? Parent, string Timestamp, string Message);
}
