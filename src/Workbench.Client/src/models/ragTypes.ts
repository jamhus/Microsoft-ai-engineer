export interface RagCitation {
  sourceFile: string;
  page: number | null;
  snippet: string;
  score: number | null;
}

export interface RagChatResponse {
  answer: string;
  citations: RagCitation[];
}

export type Turn =
  | { role: 'user'; text: string }
  | { role: 'assistant'; answer: string; citations: RagCitation[] }
  | { role: 'error'; text: string };
