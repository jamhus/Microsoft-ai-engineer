import { useState, type SyntheticEvent } from 'react';

interface ApprovalFormProps {
  suggestedCity: string;
  /** Sends the city to the paused workflow. Throws if it is no longer waiting. */
  onApprove: (city: string) => Promise<void>;
  onCancel: () => void;
}

/** Shown while the workflow waits: approve the suggested city, write another one, or stop. */
const ApprovalForm = ({ suggestedCity, onApprove, onCancel }: ApprovalFormProps) => {
  const [city, setCity] = useState(suggestedCity);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const submit = async (e: SyntheticEvent<HTMLFormElement>) => {
    e.preventDefault();
    setSending(true);
    setError(null);
    try {
      await onApprove(city);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Svaret kunde inte skickas.');
      setSending(false);
    }
  };

  return (
    <form className="card border-warning mb-4" onSubmit={(e) => void submit(e)}>
      <div className="card-body">
        <label htmlFor="approve-city" className="form-label fw-semibold">
          <i className="bi bi-pause-circle me-2" aria-hidden="true" />
          Workflowet väntar på dig. Ska resan gå hit?
        </label>
        <div className="d-flex flex-wrap gap-2">
          <input
            id="approve-city"
            type="text"
            className="form-control w-auto flex-grow-1"
            maxLength={100}
            value={city}
            onChange={(e) => setCity(e.target.value)}
            disabled={sending}
          />
          <button type="submit" className="btn btn-warning" disabled={sending || !city.trim()}>
            {city.trim() === suggestedCity ? 'Godkänn' : 'Byt stad och fortsätt'}
          </button>
          <button type="button" className="btn btn-outline-secondary" onClick={onCancel}>
            Avbryt
          </button>
        </div>
        {error && <div className="text-danger small mt-2">{error}</div>}
      </div>
    </form>
  );
};

export default ApprovalForm;
