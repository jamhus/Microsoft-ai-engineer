// Mirrors Workbench.Contracts/Speech (camelCase JSON).

export interface SsmlResponse {
  ssml: string;
}

export interface TranscriptionResult {
  text: string;
  confidence: number | null;
}
