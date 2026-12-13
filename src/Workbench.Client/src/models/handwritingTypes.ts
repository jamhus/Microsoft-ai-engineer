// Mirrors Workbench.Contracts/ContentUnderstanding (camelCase JSON).

export interface HandwritingLine {
  text: string;
  confidence: number | null;
}

export interface HandwritingResult {
  sampleId: string;
  text: string;
  lines: HandwritingLine[];
  averageConfidence: number | null;
}

export interface HandwritingSample {
  id: string;
  title: string;
  description: string;
}
