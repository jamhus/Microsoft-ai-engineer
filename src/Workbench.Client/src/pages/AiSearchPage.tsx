import { useCallback, useEffect, useState, type SyntheticEvent } from 'react';

interface DestinationResult {
  id: string;
  destination: string;
  category: string;
  rating: number;
  travelType: string;
  title: string;
  review: string;
  sentiment: string | null;
  score: number | null;
  rerankerScore: number | null;
}

interface DestinationSearchResponse {
  results: DestinationResult[];
}

type Mode = 'text' | 'vector' | 'hybrid';

const MODES: { value: Mode; label: string }[] = [
  { value: 'text', label: 'Text (BM25)' },
  { value: 'vector', label: 'Vector' },
  { value: 'hybrid', label: 'Hybrid' },
];

const DESTINATIONS = ['Barcelona', 'Mallorca', 'Lisbon', 'Rome', 'Crete'];
const CATEGORIES = [
  'Hotel',
  'Beach',
  'Nightlife',
  'Food',
  'Price',
  'People',
  'Cleanliness',
  'Transport',
  'Atmosphere',
];
const SENTIMENTS = ['positive', 'negative', 'neutral', 'mixed'];

const EXAMPLES = [
  'trouble sleeping because of noise',
  'amazing local food',
  'a quiet, restful room',
  'great value for money',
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
  const [semantic, setSemantic] = useState(true);
  const [destination, setDestination] = useState('');
  const [category, setCategory] = useState('');
  const [sentiment, setSentiment] = useState('');
  const [minRating, setMinRating] = useState(0);

  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [results, setResults] = useState<DestinationResult[] | null>(null);

  // Semantic reranking needs a text query, so it is unavailable in vector-only mode.
  const semanticAvailable = mode !== 'vector';
  const effectiveSemantic = semanticAvailable && semantic;

  const runSearch = useCallback(
    async (q: string) => {
      setLoading(true);
      setError(null);
      try {
        const res = await fetch('/api/search/destinations', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            query: q,
            mode,
            semantic: effectiveSemantic,
            destination: destination || null,
            category: category || null,
            sentiment: sentiment || null,
            minRating: minRating > 0 ? minRating : null,
          }),
        });
        if (!res.ok) throw new Error(`Request failed (HTTP ${res.status}).`);
        const data: DestinationSearchResponse = await res.json();
        setResults(data.results);
      } catch (err) {
        setError(err instanceof Error ? err.message : 'Something went wrong.');
        setResults(null);
      } finally {
        setLoading(false);
      }
    },
    [mode, effectiveSemantic, destination, category, sentiment, minRating],
  );

  // Re-run automatically whenever a control changes while a query is active (compare UX).
  useEffect(() => {
    if (committedQuery) void runSearch(committedQuery);
  }, [committedQuery, runSearch]);

  const submit = (e: SyntheticEvent<HTMLFormElement>) => {
    e.preventDefault();
    const q = query.trim();
    if (!q) return;
    setCommittedQuery(q);
  };

  const pickExample = (q: string) => {
    setQuery(q);
    setCommittedQuery(q);
  };

  const hasFilter = !!(destination || category || sentiment || minRating);

  return (
    <div className="mx-auto" style={{ maxWidth: 980 }}>
      <div className="d-flex align-items-center gap-2 mb-1">
        <i className="bi bi-search fs-3" aria-hidden="true" />
        <h1 className="h4 mb-0">AI Search Lab</h1>
      </div>
      <p className="text-secondary small mb-3">
        Synthetic destination reviews. Compare how <strong>Text</strong>, <strong>Vector</strong>{' '}
        and <strong>Hybrid</strong> retrieval (plus semantic reranking) find reviews — even when
        your words never appear in them. Destination, category, sentiment and rating are filters.
      </p>

      {/* Query */}
      <form onSubmit={submit} className="mb-3">
        <div className="input-group">
          <input
            type="text"
            className="form-control"
            placeholder="e.g. trouble sleeping because of noise"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            aria-label="Search query"
            autoFocus
          />
          <button type="submit" className="btn btn-primary" disabled={query.trim().length === 0}>
            <i className="bi bi-search me-1" aria-hidden="true" />
            Search
          </button>
        </div>
        {!committedQuery && (
          <div className="d-flex flex-wrap gap-2 mt-2">
            <span className="small text-secondary align-self-center">Try:</span>
            {EXAMPLES.map((q) => (
              <button
                key={q}
                type="button"
                className="btn btn-sm btn-outline-secondary"
                onClick={() => pickExample(q)}
              >
                {q}
              </button>
            ))}
          </div>
        )}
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
          <div
            className="form-check form-switch"
            title={semanticAvailable ? '' : 'Semantic reranking requires Text or Hybrid'}
          >
            <input
              className="form-check-input"
              type="checkbox"
              id="semantic-toggle"
              checked={effectiveSemantic}
              disabled={!semanticAvailable}
              onChange={(e) => setSemantic(e.target.checked)}
            />
            <label className="form-check-label small" htmlFor="semantic-toggle">
              Semantic reranking
            </label>
          </div>
        </div>

        <div className="col-auto">
          <label className="form-label small text-secondary mb-1">Destination</label>
          <select
            className="form-select form-select-sm"
            value={destination}
            onChange={(e) => setDestination(e.target.value)}
          >
            <option value="">All</option>
            {DESTINATIONS.map((d) => (
              <option key={d} value={d}>
                {d}
              </option>
            ))}
          </select>
        </div>

        <div className="col-auto">
          <label className="form-label small text-secondary mb-1">Category</label>
          <select
            className="form-select form-select-sm"
            value={category}
            onChange={(e) => setCategory(e.target.value)}
          >
            <option value="">All</option>
            {CATEGORIES.map((c) => (
              <option key={c} value={c}>
                {c}
              </option>
            ))}
          </select>
        </div>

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
      </div>

      {/* Pipeline */}
      <SearchPipeline mode={mode} semantic={effectiveSemantic} hasFilter={hasFilter} />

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
}: {
  mode: Mode;
  semantic: boolean;
  hasFilter: boolean;
}) => {
  const steps: { label: string; active: boolean }[] = [
    { label: 'Query', active: true },
    { label: 'BM25', active: mode === 'text' || mode === 'hybrid' },
    { label: 'Vectorize → ANN', active: mode === 'vector' || mode === 'hybrid' },
    { label: 'Fusion (RRF)', active: mode === 'hybrid' },
    { label: 'Semantic rerank', active: semantic },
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

const ResultCard = ({ r }: { r: DestinationResult }) => (
  <div className="card">
    <div className="card-body py-2">
      <div className="d-flex flex-wrap align-items-center gap-2 mb-1">
        <span className="fw-semibold">{r.title}</span>
        <span className="badge text-bg-primary">{r.destination}</span>
        <span className="badge text-bg-info">{r.category}</span>
        <span className="badge text-bg-light border">{r.travelType}</span>
        <span className="text-warning" title={`${r.rating}/5`} aria-label={`Rating ${r.rating} of 5`}>
          {stars(r.rating)}
        </span>
        {r.sentiment && <span className={`badge ${sentimentClass(r.sentiment)}`}>{r.sentiment}</span>}
        <span className="ms-auto small text-secondary">
          {r.rerankerScore != null && <>rerank {r.rerankerScore.toFixed(2)} · </>}
          score {r.score?.toFixed(3) ?? '—'}
        </span>
      </div>
      <p className="mb-0 small">{r.review}</p>
    </div>
  </div>
);

export default AiSearchPage;
