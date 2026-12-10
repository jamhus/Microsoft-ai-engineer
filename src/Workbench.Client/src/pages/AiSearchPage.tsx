import { useEffect, useState, type SyntheticEvent } from 'react';

interface ReviewResult {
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

interface AiSearchResponse {
  results: ReviewResult[];
}

type Mode = 'text' | 'vector' | 'hybrid';

const MODES: { value: Mode; label: string }[] = [
  { value: 'text', label: 'Text (BM25)' },
  { value: 'vector', label: 'Vector' },
  { value: 'hybrid', label: 'Hybrid' },
];

const CITIES = [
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
const CATEGORIES = [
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

const CUISINES = [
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
const SENTIMENTS = ['positive', 'negative', 'neutral', 'mixed'];

// Swedish questions against English reviews: keyword search has little to match on, while
// meaning-based retrieval can still find the answer.
const EXAMPLES = [
  { query: 'Bra hookah', category: 'Bars' },
  { query: 'svårt att sova', category: 'Hotels' },
  { query: 'tryggt för allergiker', category: 'Restaurants' },
  { query: 'dolda avgifter', category: 'Car Rental' },
  { query: 'funkar med barnvagn', category: 'Public Transport' },
  { query: 'fick hjälp när jag gick vilse', category: 'Locals & Hospitality' },
];

/** Bootstrap contextual class for a sentiment chip. */
const sentimentClass = (s: string | null): string => {
  switch ((s ?? '').toLowerCase()) {
    case 'positive':
      return 'text-bg-success';
    case 'negative':
      return 'text-bg-danger';
    case 'mixed':
      return 'text-bg-warning';
    default:
      return 'text-bg-secondary';
  }
};

const stars = (n: number): string => '★'.repeat(n) + '☆'.repeat(Math.max(0, 5 - n));

const AiSearchPage = () => {
  const [query, setQuery] = useState('');
  const [committedQuery, setCommittedQuery] = useState('');
  const [mode, setMode] = useState<Mode>('text');
  const [city, setCity] = useState('');
  const [category, setCategory] = useState('');
  const [cuisine, setCuisine] = useState('');
  const [sentiment, setSentiment] = useState('');
  const [minRating, setMinRating] = useState(0);
  const [maxRating, setMaxRating] = useState(0);

  // The latest answer, tagged with the request it belongs to.
  const [response, setResponse] = useState<{
    request: string;
    results: ReviewResult[] | null;
    error: string | null;
  } | null>(null);

  // Semantic reranking is always on. It needs a text query, so vector-only mode runs without it.
  const effectiveSemantic = mode !== 'vector';
  const hasFilter = !!(city || category || cuisine || sentiment || minRating || maxRating);
  const browsing = committedQuery.trim() === '' && hasFilter;

  // The request follows from the controls. There is something to search when there is a
  // committed text query OR any filter (filters alone work without typing a query).
  const request =
    committedQuery.trim() !== '' || hasFilter
      ? JSON.stringify({
          query: committedQuery.trim(),
          mode,
          semantic: effectiveSemantic,
          city: city || null,
          category: category || null,
          cuisine: cuisine || null,
          sentiment: sentiment || null,
          minRating: minRating > 0 ? minRating : null,
          maxRating: maxRating > 0 ? maxRating : null,
        })
      : null;

  // Fetch whenever the request changes (compare UX). A superseded call is aborted, so a slow
  // old answer can never overwrite a newer one. State is only set once the answer arrives.
  useEffect(() => {
    if (!request) return;
    const controller = new AbortController();

    const run = async () => {
      try {
        const res = await fetch('/api/search/reviews', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: request,
          signal: controller.signal,
        });
        if (!res.ok) throw new Error(`Request failed (HTTP ${res.status}).`);
        const data: AiSearchResponse = await res.json();
        setResponse({ request, results: data.results, error: null });
      } catch (err) {
        if (controller.signal.aborted) return;
        const message = err instanceof Error ? err.message : 'Something went wrong.';
        setResponse({ request, results: null, error: message });
      }
    };

    void run();
    return () => controller.abort();
  }, [request]);

  // Everything shown is derived, so nothing needs resetting when the controls are cleared.
  const loading = request !== null && response?.request !== request;
  const results = request ? (response?.results ?? null) : null;
  const error = request && !loading ? (response?.error ?? null) : null;

  const submit = (e: SyntheticEvent<HTMLFormElement>) => {
    e.preventDefault();
    setCommittedQuery(query.trim());
  };

  // Cuisine only applies to restaurants, so it resets when the category changes.
  const pickCategory = (value: string) => {
    setCategory(value);
    setCuisine('');
  };

  const pickExample = (example: (typeof EXAMPLES)[number]) => {
    pickCategory(example.category);
    setQuery(example.query);
    setCommittedQuery(example.query);
  };

  // Back to the starting state; with nothing to search, no results are shown.
  const reset = () => {
    setQuery('');
    setCommittedQuery('');
    setMode('text');
    setCity('');
    pickCategory('');
    setSentiment('');
    setMinRating(0);
    setMaxRating(0);
  };

  return (
    <div>
      <div className="d-flex align-items-center gap-2 mb-1">
        <i className="bi bi-search fs-3" aria-hidden="true" />
        <h1 className="h4 mb-0">AI Search Lab</h1>
      </div>
      <p className="text-secondary small mb-3">
        2,000 fictional tourist reviews from ten European cities. Compare how <strong>Text</strong>,{' '}
        <strong>Vector</strong> and <strong>Hybrid</strong> retrieval (plus semantic reranking) find
        reviews — even when your words never appear in them. City, category, sentiment and rating are
        filters.
      </p>

      {/* Query */}
      <form onSubmit={submit} className="mb-3">
        <div className="input-group">
          <input
            type="text"
            className="form-control"
            placeholder="e.g. erbjuder rök inomhus"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            aria-label="Search query"
            autoFocus
          />
          <button type="submit" className="btn btn-primary" disabled={!query.trim() && !hasFilter}>
            <i className="bi bi-search me-1" aria-hidden="true" />
            Search
          </button>
          <button type="button" className="btn btn-outline-secondary" onClick={reset}>
            <i className="bi bi-arrow-counterclockwise me-1" aria-hidden="true" />
            Reset
          </button>
        </div>
        <div className="d-flex flex-wrap gap-2 mt-2">
          <span className="small text-secondary align-self-center">Try:</span>
          {EXAMPLES.map((x) => (
            <button
              key={x.query}
              type="button"
              className="btn btn-sm btn-outline-secondary"
              title={`Filter: ${x.category}`}
              onClick={() => pickExample(x)}
            >
              {x.query}
            </button>
          ))}
        </div>
      </form>

      {/* Controls */}
      <div className="row g-3 align-items-end mb-3">
        <div className="col-auto">
          <label className="form-label small text-secondary mb-1">Retrieval mode</label>
          <div className="btn-group d-block" role="group" aria-label="Retrieval mode">
            {MODES.map((m) => (
              <button
                key={m.value}
                type="button"
                className={`btn btn-sm ${mode === m.value ? 'btn-primary' : 'btn-outline-primary'}`}
                onClick={() => setMode(m.value)}
              >
                {m.label}
              </button>
            ))}
          </div>
        </div>

        <div className="col-auto">
          <label className="form-label small text-secondary mb-1">City</label>
          <select className="form-select form-select-sm" value={city} onChange={(e) => setCity(e.target.value)}>
            <option value="">All</option>
            {CITIES.map((c) => (
              <option key={c} value={c}>
                {c}
              </option>
            ))}
          </select>
        </div>

        <div className="col-auto">
          <label className="form-label small text-secondary mb-1">Category</label>
          <select
            className="form-select form-select-sm"
            value={category}
            onChange={(e) => pickCategory(e.target.value)}
          >
            <option value="">All</option>
            {CATEGORIES.map((c) => (
              <option key={c} value={c}>
                {c}
              </option>
            ))}
          </select>
        </div>

        {category === 'Restaurants' && (
          <>
            <div className="col-auto">
              <label className="form-label small text-secondary mb-1">Cuisine</label>
              <select
                className="form-select form-select-sm"
                value={cuisine}
                onChange={(e) => setCuisine(e.target.value)}
              >
                <option value="">All</option>
                {CUISINES.map((c) => (
                  <option key={c} value={c}>
                    {c}
                  </option>
                ))}
              </select>
            </div>
          </>
        )}

        <div className="col-auto">
          <label className="form-label small text-secondary mb-1">Sentiment</label>
          <select
            className="form-select form-select-sm"
            value={sentiment}
            onChange={(e) => setSentiment(e.target.value)}
          >
            <option value="">Any</option>
            {SENTIMENTS.map((s) => (
              <option key={s} value={s}>
                {s}
              </option>
            ))}
          </select>
        </div>

        <div className="col-auto">
          <label className="form-label small text-secondary mb-1">Min rating</label>
          <select
            className="form-select form-select-sm"
            value={minRating}
            onChange={(e) => setMinRating(Number(e.target.value))}
          >
            <option value={0}>Any</option>
            {[1, 2, 3, 4, 5].map((r) => (
              <option key={r} value={r}>
                {r}+
              </option>
            ))}
          </select>
        </div>

        <div className="col-auto">
          <label className="form-label small text-secondary mb-1">Max rating</label>
          <select
            className="form-select form-select-sm"
            value={maxRating}
            onChange={(e) => setMaxRating(Number(e.target.value))}
          >
            <option value={0}>Any</option>
            {[1, 2, 3, 4, 5].map((r) => (
              <option key={r} value={r}>
                ≤{r}
              </option>
            ))}
          </select>
        </div>
      </div>

      {/* Pipeline */}
      <SearchPipeline mode={mode} semantic={effectiveSemantic} hasFilter={hasFilter} browse={browsing} />

      {/* Results */}
      {error && (
        <div className="alert alert-danger mt-3" role="alert">
          {error}
        </div>
      )}

      {loading && (
        <div className="text-secondary mt-3">
          <span className="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true" />
          Searching…
        </div>
      )}

      {!loading && results && (
        <div className="mt-3">
          <div className="small text-secondary mb-2">
            {results.length} result{results.length === 1 ? '' : 's'}
          </div>
          {results.length === 0 ? (
            <div className="text-secondary border rounded p-4 text-center">
              No reviews matched. Try a broader query or clear a filter.
            </div>
          ) : (
            <div className="d-flex flex-column gap-2">
              {results.map((r) => (
                <ResultCard key={r.id} r={r} />
              ))}
            </div>
          )}
        </div>
      )}
    </div>
  );
};

const SearchPipeline = ({
  mode,
  semantic,
  hasFilter,
  browse,
}: {
  mode: Mode;
  semantic: boolean;
  hasFilter: boolean;
  browse: boolean;
}) => {
  const steps: { label: string; active: boolean }[] = [
    { label: 'Query', active: !browse },
    { label: 'BM25', active: !browse && (mode === 'text' || mode === 'hybrid') },
    { label: 'Vectorize → ANN', active: !browse && (mode === 'vector' || mode === 'hybrid') },
    { label: 'Fusion (RRF)', active: !browse && mode === 'hybrid' },
    { label: 'Semantic rerank', active: !browse && semantic },
    { label: 'Filter', active: hasFilter },
    { label: 'Results', active: true },
  ];

  return (
    <div className="d-flex flex-wrap align-items-center gap-1 small bg-body-tertiary border rounded p-2">
      {steps.map((s, i) => (
        <span key={s.label} className="d-inline-flex align-items-center">
          <span
            className={`badge rounded-pill ${s.active ? 'text-bg-primary' : 'text-bg-light text-secondary border'}`}
          >
            {s.label}
          </span>
          {i < steps.length - 1 && <i className="bi bi-chevron-right text-secondary mx-1" aria-hidden="true" />}
        </span>
      ))}
    </div>
  );
};

const ResultCard = ({ r }: { r: ReviewResult }) => (
  <div className="card">
    <div className="card-body py-2">
      <div className="d-flex flex-wrap align-items-center gap-2 mb-1">
        <span className="fw-semibold">{r.businessName}</span>
        <span className="badge text-bg-primary">{r.city}</span>
        <span className="text-warning" title={`${r.rating}/5`} aria-label={`Rating ${r.rating} of 5`}>
          {stars(r.rating)}
        </span>
        {r.sentiment && <span className={`badge ${sentimentClass(r.sentiment)}`}>{r.sentiment}</span>}
        {r.useful > 0 && (
          <span className="small text-secondary" title={`${r.useful} people found this useful`}>
            <i className="bi bi-hand-thumbs-up me-1" aria-hidden="true" />
            {r.useful}
          </span>
        )}
        <span className="ms-auto small text-secondary">
          {r.rerankerScore != null && <>rerank {r.rerankerScore.toFixed(2)} · </>}
          score {r.score?.toFixed(3) ?? '—'}
        </span>
      </div>
      {r.categories.length > 0 && (
        <div className="d-flex flex-wrap gap-1 mb-1">
          {r.categories.slice(0, 5).map((c) => (
            <span key={c} className="badge text-bg-light border fw-normal">
              {c}
            </span>
          ))}
        </div>
      )}
      <p className="mb-1 small">{r.review}</p>
      {r.date && <div className="text-secondary" style={{ fontSize: '0.75rem' }}>{r.date.slice(0, 10)}</div>}
    </div>
  </div>
);

export default AiSearchPage;
