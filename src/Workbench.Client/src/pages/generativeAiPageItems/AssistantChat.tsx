import { useEffect, useRef, useState, type SyntheticEvent } from 'react';
import { ASSISTANT_QUESTIONS } from '../../models/generativeAiConstants';
import type { AssistantTurn } from '../../models/generativeAiTypes';

interface AssistantChatProps {
  turns: AssistantTurn[];
  loading: boolean;
  onAsk: (question: string) => void;
}

/** The conversation, the prepared questions and the composer. The page owns the server call. */
const AssistantChat = ({ turns, loading, onAsk }: AssistantChatProps) => {
  const [question, setQuestion] = useState('');
  const endRef = useRef<HTMLDivElement>(null);

  // Keep the newest message in view as the conversation grows.
  useEffect(() => {
    endRef.current?.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
  }, [turns, loading]);

  const submit = (e: SyntheticEvent<HTMLFormElement>) => {
    e.preventDefault();
    if (loading || !question.trim()) return;
    onAsk(question.trim());
    setQuestion('');
  };

  return (
    <div className="card h-100 overflow-hidden">
      <div className="card-header fw-semibold">
        <i className="bi bi-chat-dots me-2" aria-hidden="true" />
        Chat
      </div>

      <div className="card-body overflow-auto d-flex flex-column gap-3">
        {turns.length === 0 && (
          <p className="text-secondary mb-0">Ställ en fråga om byggen, deployments och incidenter.</p>
        )}
        {turns.map((turn, i) => (
          <Bubble key={i} turn={turn} />
        ))}
        {loading && (
          <div className="align-self-start bg-body-secondary rounded-3 px-3 py-2 text-secondary">
            <span className="spinner-grow spinner-grow-sm me-2" aria-hidden="true" />
            Modellen arbetar…
          </div>
        )}
        <div ref={endRef} />
      </div>

      <div className="card-footer bg-body d-flex flex-column gap-2">
        {ASSISTANT_QUESTIONS.map((q) => (
          <button
            key={q}
            type="button"
            className="btn btn-sm btn-outline-secondary text-start"
            disabled={loading}
            onClick={() => onAsk(q)}
          >
            {q}
          </button>
        ))}
        <form className="input-group" onSubmit={submit}>
          <input
            type="text"
            className="form-control"
            placeholder="Skriv en egen fråga…"
            aria-label="Fråga"
            maxLength={1000}
            value={question}
            onChange={(e) => setQuestion(e.target.value)}
            disabled={loading}
          />
          <button
            type="submit"
            className="btn btn-primary"
            disabled={loading || !question.trim()}
            aria-label="Skicka"
          >
            <i className="bi bi-send" aria-hidden="true" />
          </button>
        </form>
      </div>
    </div>
  );
};

export default AssistantChat;

const Bubble = ({ turn }: { turn: AssistantTurn }) => {
  if (turn.role === 'error') {
    return (
      <div className="alert alert-danger mb-0 py-2 px-3" role="alert">
        {turn.text}
      </div>
    );
  }

  const isUser = turn.role === 'user';
  return (
    <div
      className={`rounded-3 px-3 py-2 ${
        isUser ? 'align-self-end bg-primary text-white' : 'align-self-start bg-body-secondary'
      }`}
      style={{ maxWidth: '90%', whiteSpace: 'pre-wrap' }}
    >
      {isUser ? turn.text : turn.response.answer}
    </div>
  );
};
