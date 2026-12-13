export interface ReviewResult {
  id: string;
  businessName: string;
  city: string;
  categories: string[];
  rating: number;
  useful: number;
  date: string;
  review: string;
  sentiment: string | null;
  score: number | null;
  rerankerScore: number | null;
}

export interface AiSearchResponse {
  results: ReviewResult[];
}

export type SearchMode = 'text' | 'vector' | 'hybrid';

export interface AiSearchExample {
  query: string;
  category: string;
}
