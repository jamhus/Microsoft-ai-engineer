using System.Text.Json;

namespace Workbench.AgentEval;

/// <summary>Reads the JSON files that are copied next to the program.</summary>
public static class Files
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    public static T Read<T>(string name) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name)), Web)!;
}
