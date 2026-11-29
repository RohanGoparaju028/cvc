// The file is used for establishing the connection to the LLM 
using cvc.init;
using cvc.yaml;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using System.IO;

namespace cvc.establish;

public class Establish
{
    private static string _agentYamlFile = Path.Combine(Init.Folder, Init.AiYaml);

    public static int Run()
    {
        if (!File.Exists(_agentYamlFile))
        {
            System.Console.WriteLine($"Missing {_agentYamlFile}. Run 'cvc init' first.");
            return 1;
        }

        Connection();
        System.Console.WriteLine($"Loaded configuration from {_agentYamlFile}.");
        return 0;
    }

    public static Yaml Connection()
    {
        var deserializer = new DeserializerBuilder()
                               .WithNamingConvention(UnderscoredNamingConvention.Instance)
                               .Build();
        string content = File.ReadAllText(_agentYamlFile);
        Yaml yamlconent = deserializer.Deserialize<Yaml>(content);

        return yamlconent;

    }
}
