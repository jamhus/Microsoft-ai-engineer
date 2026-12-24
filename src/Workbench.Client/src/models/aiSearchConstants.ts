import type { AiSearchExample, SearchMode } from './aiSearchTypes';

export const MODES: { value: SearchMode; label: string }[] = [
  { value: 'text', label: 'Text (BM25)' },
  { value: 'vector', label: 'Vector' },
  { value: 'hybrid', label: 'Hybrid' },
];

export const CITIES = [
  'Amsterdam',
  'Athens',
  'Barcelona',
  'Berlin',
  'Lisbon',
  'Paris',
  'Prague',
  'Rome',
  'Stockholm',
  'Vienna',
];

// Main categories in the dataset (fixed list, not a facet query).
export const CATEGORIES = [
  'Restaurants',
  'Hotels',
  'Bars',
  'Clubs',
  'Tours & Activities',
  'Shopping Malls',
  'Locals & Hospitality',
  'Car Rental',
  'Internet & Connectivity',
  'Public Transport',
  'City Prices',
];

export const CUISINES = [
  'Austrian',
  'Chinese',
  'Czech',
  'Dutch',
  'French',
  'German',
  'Greek',
  'Indian',
  'Italian',
  'Japanese',
  'Lebanese',
  'Mexican',
  'Portuguese',
  'Spanish',
  'Swedish',
  'Thai',
  'Turkish',
];
export const SENTIMENTS = ['positive', 'negative', 'neutral', 'mixed'];

// Example questions, in English and Swedish, against English reviews. Keyword search only
// matches literal words, while meaning-based retrieval and semantic ranking can still find the answer.
export const EXAMPLES: AiSearchExample[] = [
  { query: 'Close to tourist attractions', category: 'Hotels' },
  { query: 'dolda avgifter', category: 'Car Rental' },
  { query: 'Difficult to sleep', category: 'Hotels' },
  { query: 'Tillåter rökning', category: 'Bars' },
  { query: 'tryggt för allergiker', category: 'Restaurants' },
  { query: 'Friendly people', category: 'Locals & Hospitality' },
];
