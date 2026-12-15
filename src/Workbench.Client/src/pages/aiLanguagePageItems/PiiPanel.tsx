import { useState } from 'react';
import { formatScore } from '../../helpers/languageFormat';
import type { PiiResult } from '../../models/languageTypes';

interface PiiPanelProps {
  text: string | null;
  /** Calls the API; the parent owns the server calls. */
  detect: () => Promise<PiiResult>;
}

/** PII detection on a Swedish text with fictional personal data: entity table and the redacted text. */
const PiiPanel = ({ text, detect }: PiiPanelProps) => {
  const [busy, setBusy] = useState(false);
  const [result, setResult] = useState<PiiResult | null>(null);
  const [error, setError] = useState<string | null>(null);

  const run = async () => {
    setBusy(true);
    setError(null);
    try {
      setResult(await detect());
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Anropet misslyckades.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="card mt-4">
      <div className="card-body d-flex flex-column gap-3">
        <div>
          <h2 className="h5 mb-1">Personuppgifter (PII)</h2>
          <p className="text-secondary small mb-0">
            Azure AI Language letar efter personuppgifter i en svensk text. Allt i texten är
            påhittat.
          </p>
        </div>

        <div className="border rounded p-3 bg-body-tertiary">{text ?? '…'}</div>

        <button
          className="btn btn-primary align-self-start"
          disabled={busy || text === null}
          onClick={() => void run()}
        >
          {busy ? (
            <>
              <span className="spinner-border spinner-border-sm me-2" aria-hidden="true" />
              Letar…
            </>
          ) : (
            <>
              <i className="bi bi-shield-lock me-2" aria-hidden="true" />
              Hitta personuppgifter
            </>
          )}
        </button>
        {error && <div className="alert alert-danger mb-0">{error}</div>}

        {result && (
          <>
            <div className="table-responsive">
              <table className="table table-sm align-middle mb-0">
                <thead>
                  <tr>
                    <th>Text</th>
                    <th>Kategori</th>
                    <th className="text-end">Säkerhet</th>
                  </tr>
                </thead>
                <tbody>
                  {result.entities.map((entity) => (
                    <tr key={`${entity.offset}-${entity.category}`}>
                      <td>{entity.text}</td>
                      <td>
                        <span className="badge text-bg-secondary">{entity.category}</span>
                      </td>
                      <td className="text-end">{formatScore(entity.confidenceScore)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div>
              <div className="text-secondary small mb-1">Maskad text (från tjänsten)</div>
              <div className="border rounded p-3 bg-body-tertiary font-monospace small">
                {result.redactedText}
              </div>
            </div>
          </>
        )}
      </div>
    </div>
  );
};

export default PiiPanel;
