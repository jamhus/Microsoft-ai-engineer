using System.Text.Json;
using OpenAI.Chat;

namespace Workbench.Infrastructure.GenerativeAi;

/// <summary>The three functions the model may ask for. They return fixed demo data and change nothing.</summary>
public static class DeveloperTools
{
    /// <summary>What the model sees: names and descriptions, never the C# code.</summary>
    public static readonly ChatTool[] Definitions =
    [
        ChatTool.CreateFunctionTool("GetBuildStatus", "Gets the latest build."),
        ChatTool.CreateFunctionTool("GetRecentDeployments", "Gets the latest deployment to production."),
        ChatTool.CreateFunctionTool("GetOpenIncidents", "Gets the open incidents in production."),
    ];

    /// <summary>Runs a requested tool and returns its result as JSON, or null if there is no such tool.</summary>
    public static string? Run(string name) => name switch
    {
        "GetBuildStatus" => JsonSerializer.Serialize(GetBuildStatus()),
        "GetRecentDeployments" => JsonSerializer.Serialize(GetRecentDeployments()),
        "GetOpenIncidents" => JsonSerializer.Serialize(GetOpenIncidents()),
        _ => null,
    };

    private static object GetBuildStatus() =>
        new { build = 1245, status = "Success", finished = "2026-12-22 08:42" };

    private static object GetRecentDeployments() =>
        new { environment = "Production", version = "v2.4.1", build = 1245, status = "Succeeded", deployed = "2026-12-22 09:15" };

    private static object[] GetOpenIncidents() =>
        [new { id = "INC-307", severity = "Critical", description = "Elevated error rate in the checkout API. Cause unknown.", started = "2026-12-22 09:40" }];
}
