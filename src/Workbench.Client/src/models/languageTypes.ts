// Mirrors Workbench.Contracts/Language (camelCase JSON).

export interface LanguageSampleResponse {
  text: string;
  piiText: string;
}

export interface LanguageResult {
  original: string;
  result: string;
  rawResponse: string;
}

export type LanguageAction = 'translate' | 'transliterate';

export interface PiiEntity {
  text: string;
  category: string;
  offset: number;
  length: number;
  confidenceScore: number;
}

export interface PiiResult {
  original: string;
  redactedText: string;
  entities: PiiEntity[];
  rawResponse: string;
}
