// Mirrors Workbench.Contracts/Speech (camelCase JSON).

export interface SsmlResponse {
  ssml: string;
}

export interface WarrantyToolCall {
  name: string;
  customerId: number;
  result: boolean;
}

export interface CallSummary {
  customerId: number | null;
  service: string;
  device: string;
  warrantyCoverageClaim: boolean;
  warrantyCoverageVerified: boolean;
}

export interface CallAnalysisResult {
  transcript: string;
  transcriptConfidence: number | null;
  toolCall: WarrantyToolCall | null;
  summary: CallSummary;
}
