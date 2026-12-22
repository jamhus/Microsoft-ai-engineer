import { useState } from 'react';
import { confidenceClass, formatConfidence } from '../../helpers/handwritingFormat';
import { readError } from '../../helpers/invoiceFormat';
import type { TranscriptionResult } from '../../models/speechTypes';

/**
 * Plays the prepared recording and transcribes it with Azure Speech fast transcription: audio in,
 * text out. Nothing is stored.
 */
const SpeechToTextPanel = () => {
  const [loading, setLoading] = useState(false);
  const [result, setResult] = useState<TranscriptionResult | null>(null);
  const [error, setError] = useState<string | null>(null);

  const transcribe = async () => {
    setLoading(true);
    setResult(null);
    setError(null);
    try {
      const response = await fetch('/api/speech/transcribe', { method: 'POST' });
      if (!response.ok) throw new Error(await readError(response));
      setResult(await response.json());
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Det gick inte att transkribera ljudet.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="row g-4">
      <div className="col-12 col-lg-5">
        <div className="card h-100">
          <div className="card-body d-flex flex-column gap-3">
            <h2 className="h5 mb-0">Inspelat samtal</h2>
            <audio controls src="/api/speech/call-sample" className="w-100" />
            <button
              className="btn btn-primary align-self-start"
              disabled={loading}
              onClick={() => void transcribe()}
            >
              {loading ? (
                <>
                  <span className="spinner-border spinner-border-sm me-2" aria-hidden="true" />
                  Transkriberar…
                </>
              ) : (
                <>
                  <i className="bi bi-mic me-2" aria-hidden="true" />
                  Transkribera
                </>
              )}
            </button>
            <p className="text-secondary small mb-0">
              Ljudet skickas till Azure Speech, som returnerar texten. Ingen språkmodell används.
            </p>
          </div>
        </div>
      </div>

      <div className="col-12 col-lg-7">
        <div className="card h-100">
          <div className="card-body d-flex flex-column gap-3">
            {error && <div className="alert alert-danger mb-0">{error}</div>}
            {!result && !error && !loading && (
              <p className="text-secondary mb-0">Lyssna på samtalet och tryck på Transkribera.</p>
            )}
            {loading && <p className="text-secondary mb-0">Transkriberar ljudet…</p>}

            {result && (
              <div>
                <div className="d-flex justify-content-between align-items-center mb-2">
                  <h2 className="h6 mb-0">Transkript</h2>
                  <span className={`badge ${confidenceClass(result.confidence)}`}>
                    Säkerhet {formatConfidence(result.confidence)}
                  </span>
                </div>
                <div className="border rounded p-3 bg-body-tertiary">{result.text}</div>
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};

export default SpeechToTextPanel;
