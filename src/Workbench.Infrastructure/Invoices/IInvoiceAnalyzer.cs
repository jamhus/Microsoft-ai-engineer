using Workbench.Contracts.Invoices;

namespace Workbench.Infrastructure.Invoices;

/// <summary>
/// Boundary between the endpoint and Azure Document Intelligence. The uploaded document is
/// passed in memory and never stored (ADR 013).
/// </summary>
public interface IInvoiceAnalyzer
{
    Task<InvoiceAnalysisResult> AnalyzeAsync(BinaryData document, CancellationToken ct);
}
