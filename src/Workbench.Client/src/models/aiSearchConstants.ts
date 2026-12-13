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

// Swedish questions against English reviews: keyword search has little to match on, while
// meaning-based retrieval can still find the answer.
export const EXAMPLES: AiSearchExample[] = [
  { query: 'Bra hookah', category: 'Bars' },
  { query: 'svårt att sova', category: 'Hotels' },
  { query: 'tryggt för allergiker', category: 'Restaurants' },
  { query: 'dolda avgifter', category: 'Car Rental' },
  { query: 'funkar med barnvagn', category: 'Public Transport' },
  { query: 'fick hjälp när jag gick vilse', category: 'Locals & Hospitality' },
];
