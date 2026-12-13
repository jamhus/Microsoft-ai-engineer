namespace Workbench.Contracts.Speech;

/// <summary>The warranty tool the model asked for, as executed locally by the API.</summary>
public record WarrantyToolCall(string Name, int CustomerId, bool Result);

/// <summary>
/// The final structured JSON of the call. <c>WarrantyCoverageClaim</c> is what the caller says;
/// <c>WarrantyCoverageVerified</c> is what the local CheckWarranty tool returned — a deliberately
/// synthetic check, not real warranty validation.
/// </summary>
public record CallSummary(
    int? CustomerId,
    string Service,
    string Device,
    bool WarrantyCoverageClaim,
    bool WarrantyCoverageVerified);

/// <summary>The whole chain: transcript, structured fields, the tool call and the final JSON.</summary>
public record CallAnalysisResult(
    string Transcript,
    double? TranscriptConfidence,
    WarrantyToolCall? ToolCall,
    CallSummary Summary);
