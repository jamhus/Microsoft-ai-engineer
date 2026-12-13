using System.Text.Json;
using Azure.AI.OpenAI;
using OpenAI.Chat;
using Workbench.Contracts.Speech;

namespace Workbench.Infrastructure.Speech;

/// <summary>
/// STT → structured extraction → model tool request → local CheckWarranty → final JSON.
/// Two chat calls on purpose: the first uses structured output (JSON schema), the second lets the
/// model ask for the CheckWarranty tool, which .NET executes locally.
/// </summary>
public class CallAnalyzer
{
    private const string ExtractionPrompt =
        "Extract the fields from this customer-support call transcript. " +
        "customerId is null if no id is stated. service is a short phrase for what the customer wants " +
        "(for example 'battery replacement'). device is the product named. " +
        "warrantyCoverageClaim is true only if the customer says they have warranty.";

    private const string ToolPrompt =
        "You handle warranty questions. If the customer claims warranty and gave a customer id, " +
        "call CheckWarranty with that id.";

    private const string ExtractionSchema = """
        {
          "type": "object",
          "properties": {
            "customerId": { "type": ["integer", "null"] },
            "service": { "type": "string" },
            "device": { "type": "string" },
            "warrantyCoverageClaim": { "type": "boolean" }
          },
          "required": ["customerId", "service", "device", "warrantyCoverageClaim"],
          "additionalProperties": false
        }
        """;

    private const string ToolSchema = """
        {
          "type": "object",
          "properties": { "customerId": { "type": "integer" } },
          "required": ["customerId"],
          "additionalProperties": false
        }
        """;

    private record Extraction(int? CustomerId, string Service, string Device, bool WarrantyCoverageClaim);

    private readonly FastTranscriber _transcriber;
    private readonly AzureOpenAIClient _openai;
    private readonly SpeechOptions _options;

    public CallAnalyzer(FastTranscriber transcriber, AzureOpenAIClient openai, SpeechOptions options)
    {
        _transcriber = transcriber;
        _openai = openai;
        _options = options;
    }

    /// <summary>The synthetic warranty check from the plan: only customer 4341 is covered.</summary>
    public static bool CheckWarranty(int customerId) => customerId == 4341;

    public async Task<CallAnalysisResult> AnalyzeAsync(byte[] wav, string fileName, CancellationToken ct)
    {
        var transcript = await _transcriber.TranscribeAsync(wav, fileName, ct);
        var chat = _openai.GetChatClient(_options.ChatDeployment);

        // 1. Structured extraction.
        var extractionCompletion = await chat.CompleteChatAsync(
            [new SystemChatMessage(ExtractionPrompt), new UserChatMessage(transcript.Text)],
            new ChatCompletionOptions
            {
                ResponseFormat = ChatResponseFormat.CreateJsonSchemaFormat(
                    "call_extraction", BinaryData.FromString(ExtractionSchema), jsonSchemaIsStrict: true)
            },
            ct);
        var extraction = JsonSerializer.Deserialize<Extraction>(
            extractionCompletion.Value.Content[0].Text,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("The model returned no extraction.");

        // 2. Tool request: the model decides whether to call CheckWarranty; .NET runs it locally.
        var toolOptions = new ChatCompletionOptions();
        toolOptions.Tools.Add(ChatTool.CreateFunctionTool(
            "CheckWarranty",
            "Checks whether a customer is covered by warranty.",
            BinaryData.FromString(ToolSchema)));
        var toolCompletion = await chat.CompleteChatAsync(
            [new SystemChatMessage(ToolPrompt), new UserChatMessage(transcript.Text)],
            toolOptions,
            ct);

        WarrantyToolCall? toolCall = null;
        var request = toolCompletion.Value.ToolCalls.FirstOrDefault(c => c.FunctionName == "CheckWarranty");
        if (request is not null)
        {
            using var args = JsonDocument.Parse(request.FunctionArguments);
            var customerId = args.RootElement.GetProperty("customerId").GetInt32();
            toolCall = new WarrantyToolCall("CheckWarranty", customerId, CheckWarranty(customerId));
        }

        return new CallAnalysisResult(
            transcript.Text,
            transcript.Confidence,
            toolCall,
            new CallSummary(
                extraction.CustomerId,
                extraction.Service,
                extraction.Device,
                extraction.WarrantyCoverageClaim,
                toolCall?.Result ?? false
            )
        );
    }
}
