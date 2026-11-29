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
                System.Console.WriteLine("cvc currently establishing a connection to your LLM model");
                return Establish.Run();
            case "save":
                var message = string.Join(" ", args.Skip(1));
                if (string.IsNullOrWhiteSpace(message))
                {
                    System.Console.WriteLine("Usage: cvc save <message>");
                    return 1;
                }
                return Snapshots.Save(message);
            case "log":
                return Snapshots.Log();
            default:
                System.Console.WriteLine($"cvc <<{command}>> is either under construction or donot supported");
                return 1;
        }
    }
}
