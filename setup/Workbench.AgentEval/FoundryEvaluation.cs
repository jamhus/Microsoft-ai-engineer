using System.ClientModel;
using System.ClientModel.Primitives;
using System.Text.Json;
using OpenAI.Evals;

namespace Workbench.AgentEval;

/// <summary>What the evaluator said about one item. <c>Passed</c> is null if it did not judge it, for example because no tool was called.</summary>
public record Verdict(bool? Passed, string Reason);

/// <summary>What the evaluator judges: the question, and the agent's whole turn as messages.</summary>
public record EvaluationItem(object Query, IReadOnlyList<object> Response, object ToolDefinitions);

/// <summary>
/// One of Foundry's built-in evaluators, where a model judges the answers. The client has no typed models yet, so the
/// requests and answers are plain JSON.
/// </summary>
public class FoundryEvaluation(EvaluationClient client, string judgeDeployment, string name, string evaluator)
{
    /// <summary>Starts a run and waits until it is finished. The verdicts come in the same order as the items.</summary>
    public async Task<(List<Verdict> Verdicts, string ReportUrl)> RunAsync(string runName, IReadOnlyList<EvaluationItem> items)
    {
        var evaluationId = await FindEvaluationAsync() ?? await CreateEvaluationAsync();

        var run = await ReadAsync(client.CreateEvaluationRunAsync(evaluationId, Json(new
        {
            name = runName,
            data_source = new
            {
                type = "jsonl",
                source = new { type = "file_content", content = items.Select(ToJson) },
            },
        })));
        var runId = run.GetProperty("id").GetString()!;

        while (run.GetProperty("status").GetString() is "queued" or "in_progress")
        {
            await Task.Delay(TimeSpan.FromSeconds(5));
            run = await ReadAsync(client.GetEvaluationRunAsync(evaluationId, runId, new RequestOptions()));
        }

        var status = run.GetProperty("status").GetString();
        if (status != "completed") throw new InvalidOperationException($"The evaluation run ended as {status}: {run.GetProperty("error")}");

        var output = await ReadAsync(client.GetEvaluationRunOutputItemsAsync(
            evaluationId, runId, limit: 100, order: null, after: null, outputItemStatus: null, new RequestOptions()));
        var verdicts = output.GetProperty("data").EnumerateArray()
            .OrderBy(item => item.GetProperty("datasource_item_id").GetInt32()).Select(ReadVerdict).ToList();
        if (verdicts.Count != items.Count) throw new InvalidOperationException($"Got {verdicts.Count} verdicts for {items.Count} items.");
        return (verdicts, run.GetProperty("report_url").GetString()!);
    }

    // All runs belong to the same evaluation, because the portal compares runs within one evaluation.
    private async Task<string?> FindEvaluationAsync()
    {
        var list = await ReadAsync(client.GetEvaluationsAsync(
            limit: 100, orderBy: null, order: "desc", after: null, new RequestOptions()));
        return list.GetProperty("data").EnumerateArray()
            .Where(e => e.GetProperty("name").GetString() == name)
            .Select(e => e.GetProperty("id").GetString())
            .FirstOrDefault();
    }

    private async Task<string> CreateEvaluationAsync()
    {
        var evaluation = await ReadAsync(client.CreateEvaluationAsync(Json(new
        {
            name,
            data_source_config = new
            {
                type = "custom",
                item_schema = new
                {
                    type = "object",
                    properties = new
                    {
                        query = new { anyOf = new object[] { new { type = "string" }, new { type = "array", items = new { type = "object" } } } },
                        response = new { type = "array", items = new { type = "object" } },
                        tool_definitions = new { type = "array", items = new { type = "object" } },
                    },
                    required = new[] { "query", "response", "tool_definitions" },
                },
            },
            testing_criteria = new[]
            {
                new
                {
                    type = "azure_ai_evaluator",
                    name = evaluator,
                    evaluator_name = $"builtin.{evaluator}",
                    initialization_parameters = new { deployment_name = judgeDeployment },
                    data_mapping = new
                    {
                        query = "{{item.query}}",
                        response = "{{item.response}}",
                        tool_definitions = "{{item.tool_definitions}}",
                    },
                },
            },
        })));
        return evaluation.GetProperty("id").GetString()!;
    }

    private static object ToJson(EvaluationItem item) =>
        new { item = new { query = item.Query, response = item.Response, tool_definitions = item.ToolDefinitions } };

    private static Verdict ReadVerdict(JsonElement item)
    {
        var result = item.GetProperty("results")[0];
        bool? passed = result.TryGetProperty("passed", out var p) && p.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? p.GetBoolean() : null;
        var reason = result.TryGetProperty("reason", out var r) ? r.ToString() : "";
        return new Verdict(passed, reason);
    }

    private static BinaryContent Json(object value) => BinaryContent.Create(BinaryData.FromObjectAsJson(value));

    private static async Task<JsonElement> ReadAsync(Task<ClientResult> call) =>
        JsonDocument.Parse((await call).GetRawResponse().Content).RootElement;
}
