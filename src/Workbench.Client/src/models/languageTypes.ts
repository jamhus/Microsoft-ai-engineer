// Mirrors Workbench.Contracts/Language (camelCase JSON).

export interface LanguageSampleResponse {
  text: string;
}

export interface LanguageResult {
  original: string;
  result: string;
  rawResponse: string;
}

export type LanguageAction = 'translate' | 'transliterate';
