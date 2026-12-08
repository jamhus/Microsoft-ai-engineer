import { useEffect, useRef, useState, type SyntheticEvent } from 'react';

interface RagCitation {
  sourceFile: string;
  page: number | null;
  snippet: string;
  score: number | null;
}

interface RagChatResponse {
  answer: string;
  citations: RagCitation[];
}

type Turn =
  | { role: 'user'; text: string }
  | { role: 'assistant'; answer: string; citations: RagCitation[] }
  | { role: 'error'; text: string };

/** A few questions answerable from the indexed BMW Group reports, for quick testing. */
const EXAMPLE_QUESTIONS = [
  "What was BMW Group's profit before tax in 2022?",
  'How many vehicles did the BMW Group deliver to customers in 2022?',
  "What is the BMW Group's strategy for electromobility?",
  "What are the BMW Group's CO2 emission reduction targets?",
  "What is BMW's equality and diversity results?",
];

const RagChatPage = () => {
  const [question, setQuestion] = useState('');
  const [loading, setLoading] = useState(false);
  const [turns, setTurns] = useState<Turn[]>([]);
  const endRef = useRef<HTMLDivElement>(null);

  // Keep the newest message in view as the conversation grows.
  useEffect(() => {
    endRef.current?.scrollIntoView({ behavior: 'smooth', block: 'end' });
  }, [turns, loading]);

  const runQuestion = async (q: string) => {
    const trimmed = q.trim();
    if (!trimmed || loading) return;

    setTurns((t) => [...t, { role: 'user', text: trimmed }]);
    setQuestion('');
    setLoading(true);

    try {
      const res = await fetch('/api/rag/chat', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ question: trimmed }),
      });

      if (!res.ok) {
        throw new Error(`Request failed (HTTP ${res.status}).`);
      }

      const data: RagChatResponse = await res.json();
      setTurns((t) => [
        ...t,
        { role: 'assistant', answer: data.answer, citations: data.citations },
      ]);
    } catch (err) {
      const text = err instanceof Error ? err.message : 'Something went wrong.';
      setTurns((t) => [...t, { role: 'error', text }]);
    } finally {
      setLoading(false);
    }
  };

  const ask = (e: SyntheticEvent<HTMLFormElement>) => {
    e.preventDefault();
    void runQuestion(question);
  };

  return (
    <div className="d-flex flex-column mx-auto" style={{ maxWidth: 860, height: 'calc(100vh - 3rem)' }}>
      <div className="d-flex align-items-center gap-2 mb-1">
        <i className="bi bi-chat-dots fs-3" aria-hidden="true" />
        <h1 className="h4 mb-0">RAG Chat</h1>
      </div>
      <p className="text-secondary small mb-3">
        Grounded answers from the pre-indexed BMW Group reports — hybrid + semantic retrieval
        with page-level citations. Each question is answered independently.
      </p>

      {/* Conversation window */}
      <div className="card flex-grow-1 overflow-hidden">
        <div className="card-body overflow-auto d-flex flex-column gap-3">
          {turns.length === 0 && !loading ? (
            <EmptyState onPick={runQuestion} />
          ) : (
            turns.map((turn, i) => <Bubble key={i} turn={turn} />)
          )}

          {loading && (
            <div className="d-flex justify-content-start">
              <div className="bg-body-secondary rounded-3 px-3 py-2">
                <span className="spinner-grow spinner-grow-sm me-2" aria-hidden="true" />
                <span className="text-secondary">Thinking…</span>
              </div>
            </div>
          )}

          <div ref={endRef} />
        </div>

        {/* Composer */}
        <div className="card-footer bg-body">
          <form onSubmit={ask}>
            <div className="input-group">
              <input
                type="text"
                className="form-control"
                placeholder="Ask about the BMW Group reports…"
                value={question}
                onChange={(e) => setQuestion(e.target.value)}
                disabled={loading}
                aria-label="Question"
                autoFocus
              />
              <button
                type="submit"
                className="btn btn-primary"
                disabled={loading || question.trim().length === 0}
                aria-label="Send"
              >
                <i className="bi bi-send" aria-hidden="true" />
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>
  );
};

export default RagChatPage;

/** Welcome screen shown when the conversation is empty. */
const EmptyState = ({ onPick }: { onPick: (q: string) => void }) => {
  return (
    <div className="m-auto text-center" style={{ maxWidth: 620 }}>
      <i className="bi bi-chat-square-text fs-1 text-secondary" aria-hidden="true" />
      <p className="text-secondary mt-2 mb-3">
        Ask a question, or start with one of these:
      </p>
      <div className="d-flex flex-wrap justify-content-center gap-2">
        {EXAMPLE_QUESTIONS.map((q) => (
          <button
            key={q}
            type="button"
            className="btn btn-sm btn-outline-secondary"
            onClick={() => onPick(q)}
          >
            {q}
          </button>
        ))}
      </div>
    </div>
  );
};

/** A single conversation turn: user question, grounded answer, or an error. */
const Bubble = ({ turn }: { turn: Turn }) => {
  if (turn.role === 'user') {
    return (
      <div className="d-flex justify-content-end">
        <div
          className="bg-primary text-white rounded-3 px-3 py-2"
          style={{ maxWidth: '80%', whiteSpace: 'pre-wrap' }}
        >
          {turn.text}
        </div>
      </div>
    );
  }

  if (turn.role === 'error') {
    return (
      <div className="d-flex justify-content-start">
        <div className="alert alert-danger mb-0 py-2 px-3" role="alert" style={{ maxWidth: '85%' }}>
          <i className="bi bi-exclamation-triangle me-2" aria-hidden="true" />
          {turn.text}
        </div>
      </div>
    );
  }

  return (
    <div className="d-flex justify-content-start">
      <div className="bg-body-secondary rounded-3 px-3 py-2" style={{ maxWidth: '85%' }}>
        <div style={{ whiteSpace: 'pre-wrap' }}>{turn.answer}</div>

        {turn.citations.length > 0 && (
          <details className="mt-2">
            <summary className="small text-secondary" style={{ cursor: 'pointer' }}>
              Sources <span className="badge text-bg-secondary">{turn.citations.length}</span>
            </summary>
            <ol className="list-group list-group-numbered mt-2">
              {turn.citations.map((c, i) => (
                <li key={i} className="list-group-item bg-transparent px-0 py-2 border-0 border-top">
                  <div className="d-flex flex-wrap align-items-center gap-2 mb-1">
                    <span className="fw-semibold small">{c.sourceFile}</span>
                    {c.page != null && (
                      <span className="badge text-bg-light border">p. {c.page}</span>
                    )}
                    {c.score != null && (
                      <span className="badge text-bg-light border">score {c.score.toFixed(2)}</span>
                    )}
                  </div>
                  <p className="small text-secondary mb-0" style={{ whiteSpace: 'pre-wrap' }}>
                    {c.snippet.trim()}
                  </p>
                </li>
              ))}
            </ol>
          </details>
        )}
      </div>
    </div>
  );
};
