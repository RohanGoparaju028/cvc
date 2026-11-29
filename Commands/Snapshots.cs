using System.Globalization;
using System.Text.Json;
using cvc.init;

namespace cvc.snapshots;

public static class Snapshots
{
    private const string HeadPrefix = "refs/heads/";
    private static readonly string StoreDirectory = Init.Folder;
    private static readonly string HeadPath = Path.Combine(StoreDirectory, "HEAD");
    private static readonly string HeadsDirectory = Path.Combine(StoreDirectory, "refs", "heads");
    private static readonly string SnapshotsDirectory = Path.Combine(StoreDirectory, "snapshots");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static int Save(string message)
    {
        if (!HasStore()) return 1;
        if (string.IsNullOrWhiteSpace(message)) return Error("Usage: cvc save <message>");
        var branch = ReadHead();
        var tip = ReadTip(branch);
        var id = WriteSnapshot(branch, tip == null ? Array.Empty<string>() : new[] { tip }, message);
        Console.WriteLine($"Saved {id}");
        return 0;
    }

    public static int Log(params string[] args)
    {
        if (!HasStore()) return 1;
        if (args.Length != 0) return Error("Usage: cvc log");
        var id = ReadTip(ReadHead());
        if (id == null) Console.WriteLine("No snapshots yet.");
        while (id != null)
        {
            var snapshot = LoadSnapshot(id);
            if (snapshot == null) return 1;
            Print(snapshot);
            id = snapshot.Parents.FirstOrDefault();
        }
        return 0;
    }

    public static int Branch(params string[] args)
    {
        if (!HasStore()) return 1;
        if (args.Length != 1) return Error("Usage: cvc branch <name>");
        var name = args[0];
        if (!ValidName(name)) return Error("Invalid branch name.");
        if (File.Exists(BranchPath(name))) return Error($"Branch {name} already exists.");
        var tip = ReadTip(ReadHead());
        if (tip == null) return Error("No snapshots yet; save before creating a branch.");
        WriteTip(name, tip);
        Console.WriteLine($"Created branch {name}.");
        return 0;
    }

    public static int Checkout(params string[] args)
    {
        if (!HasStore()) return 1;
        if (args.Length != 1) return Error("Usage: cvc checkout <name>");
        var name = args[0];
        if (!ExistingBranch(name)) return 1;
        WriteHead(name);
        Console.WriteLine($"Switched to {name}.");
        return 0;
    }

    public static int Compare(params string[] args)
    {
        if (!HasStore()) return 1;
        if (args.Length != 2) return Error("Usage: cvc compare <a> <b>");
        if (!args.All(ExistingBranch)) return 1;
        var cache = new Dictionary<string, Snapshot>();
        var aTip = ReadTip(args[0]);
        if (Walk(aTip, cache) == null) return 1;
        var bTip = ReadTip(args[1]);
        if (Walk(bTip, cache) == null) return 1;
        var a = Reachable(aTip, cache);
        var b = Reachable(bTip, cache);
        PrintOnly(args[0], a, b);
        PrintOnly(args[1], b, a);
        return 0;
    }

    public static int Combine(params string[] args)
    {
        if (!HasStore()) return 1;
        if (args.Length != 1) return Error("Usage: cvc combine <name>");
        var name = args[0];
        if (!ExistingBranch(name)) return 1;
        var other = ReadTip(name);
        if (other == null) return Error("Nothing to combine: the branch has no snapshots.");
        var branch = ReadHead();
        var current = ReadTip(branch);
        if (current == null) return Error("No snapshots yet; save before combining.");
        var id = WriteSnapshot(branch, new[] { current, other }, $"combine {name}");
        Console.WriteLine($"Combined {name} into {branch} as {id}.");
        return 0;
    }

    private static bool HasStore()
    {
        if (Directory.Exists(StoreDirectory)) return true;
        Error("Run 'cvc init' first.");
        return false;
    }

    private static int Error(string message)
    {
        Console.WriteLine(message);
        return 1;
    }

    private static bool ValidName(string name) => name.Length is >= 1 and <= 64
        && name.All(c => char.IsLetterOrDigit(c) || c is '-' or '_');

    private static bool ExistingBranch(string name)
    {
        if (!ValidName(name))
        {
            Error("Invalid branch name.");
            return false;
        }
        if (!File.Exists(BranchPath(name)))
        {
            Error($"No branch named {name}.");
            return false;
        }
        return true;
    }

    private static void WriteHead(string branch) => File.WriteAllText(HeadPath, HeadPrefix + branch);

    private static void WriteTip(string branch, string id)
    {
        Directory.CreateDirectory(HeadsDirectory);
        File.WriteAllText(BranchPath(branch), id);
    }

    private static string ReadHead() => File.Exists(HeadPath)
        ? File.ReadAllText(HeadPath).Trim()[HeadPrefix.Length..] : "main";

    private static string? ReadTip(string branch)
    {
        var path = BranchPath(branch);
        var id = File.Exists(path) ? File.ReadAllText(path).Trim() : "";
        return id.Length == 0 ? null : id;
    }

    private static string WriteSnapshot(string branch, IReadOnlyList<string> parents, string message)
    {
        Directory.CreateDirectory(SnapshotsDirectory);
        var id = Guid.NewGuid().ToString("N")[..12];
        var snapshot = new Snapshot(id, parents, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), message);
        using (var file = File.Open(SnapshotPath(id), FileMode.CreateNew))
        {
            JsonSerializer.Serialize(file, snapshot, JsonOptions);
        }
        WriteHead(branch);
        WriteTip(branch, id);
        return id;
    }

    private static Snapshot? LoadSnapshot(string id)
    {
        if (!File.Exists(SnapshotPath(id)))
        {
            Console.Error.WriteLine($"Missing snapshot {id}.");
            return null;
        }
        using var file = File.OpenRead(SnapshotPath(id));
        return JsonSerializer.Deserialize<Snapshot>(file, JsonOptions)!;
    }

    private static Dictionary<string, Snapshot>? Walk(string? tip, Dictionary<string, Snapshot> cache)
    {
        var pending = new Stack<string>();
        if (tip != null) pending.Push(tip);
        while (pending.TryPop(out var id))
        {
            if (cache.ContainsKey(id)) continue;
            var snapshot = LoadSnapshot(id);
            if (snapshot == null) return null;
            cache.Add(id, snapshot);
            foreach (var parent in snapshot.Parents) pending.Push(parent);
        }
        return cache;
    }

    private static Dictionary<string, Snapshot> Reachable(string? tip, Dictionary<string, Snapshot> cache)
    {
        var visited = new HashSet<string>();
        var pending = new Stack<string>();
        if (tip != null) pending.Push(tip);
        while (pending.TryPop(out var id))
        {
            if (!visited.Add(id)) continue;
            foreach (var parent in cache[id].Parents) pending.Push(parent);
        }
        return visited.ToDictionary(id => id, id => cache[id]);
    }

    private static void PrintOnly(string branch, Dictionary<string, Snapshot> snapshots, Dictionary<string, Snapshot> other)
    {
        Console.WriteLine($"Only in {branch}:");
        foreach (var snapshot in snapshots.Where(pair => !other.ContainsKey(pair.Key))
            .Select(pair => pair.Value).OrderByDescending(snapshot => snapshot.Timestamp, StringComparer.Ordinal))
        {
            Print(snapshot);
        }
    }

    private static void Print(Snapshot snapshot) => Console.WriteLine($"{snapshot.Id} {snapshot.Timestamp} {snapshot.Message}");
    private static string BranchPath(string name) => Path.Combine(HeadsDirectory, name);
    private static string SnapshotPath(string id) => Path.Combine(SnapshotsDirectory, $"{id}.json");
    private sealed record Snapshot(string Id, IReadOnlyList<string> Parents, string Timestamp, string Message);
}
