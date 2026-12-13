import { useState } from 'react';
import { confidenceClass, formatConfidence } from '../../helpers/handwritingFormat';
import { readError } from '../../helpers/invoiceFormat';
import type { CallAnalysisResult } from '../../models/speechTypes';

/**
 * Plays the prepared warranty call and analyses it: Speech fast transcription, structured
 * extraction, a model tool request and the local CheckWarranty tool. Nothing is stored.
 */
const SpeechToTextPanel = () => {
  const [loading, setLoading] = useState(false);
  const [result, setResult] = useState<CallAnalysisResult | null>(null);
  const [error, setError] = useState<string | null>(null);

  const analyze = async () => {
    setLoading(true);
    setResult(null);
    setError(null);
    try {
      const response = await fetch('/api/speech/analyze-call', { method: 'POST' });
      if (!response.ok) throw new Error(await readError(response));
      setResult(await response.json());
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Det gick inte att analysera samtalet.');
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
              onClick={() => void analyze()}
            >
              {loading ? (
                <>
                  <span className="spinner-border spinner-border-sm me-2" aria-hidden="true" />
                  Analyserar…
                </>
              ) : (
                <>
                  <i className="bi bi-mic me-2" aria-hidden="true" />
                  Analysera samtal
                </>
              )}
            </button>
            <p className="text-secondary small mb-0">
              Samtalet transkriberas med Azure Speech, modellen plockar ut fälten och ber om
              verktyget <code>CheckWarranty</code>, som API:et kör lokalt. Garantikontrollen är
              syntetisk: bara kund 4341 har garanti.
            </p>
          </div>
        </div>
      </div>

      <div className="col-12 col-lg-7">
        <div className="card h-100">
          <div className="card-body d-flex flex-column gap-3">
            {error && <div className="alert alert-danger mb-0">{error}</div>}
            {!result && !error && !loading && (
              <p className="text-secondary mb-0">Lyssna på samtalet och tryck på Analysera samtal.</p>
            )}
            {loading && <p className="text-secondary mb-0">Transkriberar och analyserar…</p>}

            {result && (
              <>
                <div>
                  <div className="d-flex justify-content-between align-items-center mb-2">
                    <h2 className="h6 mb-0">Transkript</h2>
                    <span className={`badge ${confidenceClass(result.transcriptConfidence)}`}>
                      Säkerhet {formatConfidence(result.transcriptConfidence)}
                    </span>
                  </div>
                  <div className="border rounded p-3 bg-body-tertiary">{result.transcript}</div>
                </div>

                <div>
                  <h2 className="h6 mb-2">Verktygsanrop</h2>
                  {result.toolCall ? (
                    <div className="d-flex align-items-center gap-2 flex-wrap">
                      <code>
                        {result.toolCall.name}({result.toolCall.customerId})
                      </code>
                      <i className="bi bi-arrow-right" aria-hidden="true" />
                      <span
                        className={`badge ${result.toolCall.result ? 'text-bg-success' : 'text-bg-danger'}`}
                      >
                        {result.toolCall.result ? 'Garanti gäller' : 'Ingen garanti'}
                      </span>
                    </div>
                  ) : (
                    <p className="text-secondary mb-0">Modellen bad inte om något verktyg.</p>
                  )}
                </div>

                <div>
                  <h2 className="h6 mb-2">Slutlig JSON</h2>
                  <pre className="border rounded p-3 mb-0 bg-body-tertiary small">
                    <code>{JSON.stringify(result.summary, null, 2)}</code>
                  </pre>
                </div>
              </>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};

export default SpeechToTextPanel;
