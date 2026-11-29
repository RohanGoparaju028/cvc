// Main entry point for managing all commands 
using cvc.init;
using cvc.establish;
using cvc.snapshots;
namespace cvc;

public class Program
{

    public static int Main(string[] args)
    {
        var command = args.Length == 0 ? "help" : args[0];
        var rest = args.Skip(1).ToArray();
        switch (command)
        {
            case "help":
                System.Console.WriteLine("cvc stands for context version control. The main purpose of cvc is to track the ever changing context,design patterns and decisions that are set in the current ai agent conversation to ensure modularity and determinism when different AI models are used by same/different user ");
                System.Console.WriteLine("cvc init creates .cvc/agent.yaml for configuration and .cvc/AGENTS.md for agent instructions.");
                return 0;

            case "init":
                Init.Initialize(); // This function creates initialzes cvc in the current working directory
                return 0;
            case "establish":
                return Establish.Run();
            case "save":
                return Snapshots.Save(string.Join(" ", rest));
            case "log":
                return Snapshots.Log(rest);
            case "branch":
                return Snapshots.Branch(rest);
            case "checkout":
                return Snapshots.Checkout(rest);
            case "compare":
                return Snapshots.Compare(rest);
            case "combine":
                return Snapshots.Combine(rest);
            default:
                System.Console.WriteLine($"cvc <<{command}>> is either under construction or donot supported");
                return 1;
        }
    }
}
