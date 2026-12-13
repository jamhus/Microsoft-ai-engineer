import { useState } from 'react';
import { confidenceClass, formatConfidence, sampleImageUrl } from '../../helpers/handwritingFormat';
import { readError } from '../../helpers/invoiceFormat';
import { HANDWRITING_SAMPLES } from '../../models/handwritingConstants';
import type { HandwritingResult } from '../../models/handwritingTypes';

/** Reads one of the prepared handwriting images with Content Understanding (prebuilt-read). */
const HandwritingPanel = () => {
  const [sampleId, setSampleId] = useState(HANDWRITING_SAMPLES[0].id);
  const [loading, setLoading] = useState(false);
  const [result, setResult] = useState<HandwritingResult | null>(null);
  const [error, setError] = useState<string | null>(null);

  const pickSample = (id: string) => {
    setSampleId(id);
    setResult(null);
    setError(null);
  };

  const read = async () => {
    const requested = sampleId;
    setLoading(true);
    setResult(null);
    setError(null);
    try {
      const response = await fetch('/api/content/handwriting', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ sampleId: requested }),
      });
      if (!response.ok) throw new Error(await readError(response));
      setResult(await response.json());
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Det gick inte att läsa ut texten.');
    } finally {
      setLoading(false);
    }
  };

  // A late answer for a sample that is no longer selected is not shown.
  const shown = result && result.sampleId === sampleId ? result : null;

  return (
    <>
      <div className="row g-3 mb-4">
        {HANDWRITING_SAMPLES.map((s) => (
          <div className="col-12 col-md-6" key={s.id}>
            <button
              type="button"
              className={`card w-100 text-start h-100 ${sampleId === s.id ? 'border-primary border-2' : ''}`}
              onClick={() => pickSample(s.id)}
              aria-pressed={sampleId === s.id}
            >
              <div className="card-body">
                <div className="fw-semibold">{s.title}</div>
                <div className="text-secondary small">{s.description}</div>
              </div>
            </button>
          </div>
        ))}
      </div>

      <div className="row g-4">
        <div className="col-12 col-lg-6">
          <div className="card h-100">
            <div className="card-body d-flex flex-column gap-3">
              <h2 className="h5 mb-0">Bild</h2>
              <img
                src={sampleImageUrl(sampleId)}
                alt="Handskriven text"
                className="img-fluid rounded border"
              />
              <button
                className="btn btn-primary align-self-start"
                disabled={loading}
                onClick={() => void read()}
              >
                {loading ? (
                  <>
                    <span className="spinner-border spinner-border-sm me-2" aria-hidden="true" />
                    Läser ut…
                  </>
                ) : (
                  <>
                    <i className="bi bi-pen me-2" aria-hidden="true" />
                    Läs ut text
                  </>
                )}
              </button>
            </div>
          </div>
        </div>

        <div className="col-12 col-lg-6">
          <div className="card h-100">
            <div className="card-body">
              <div className="d-flex justify-content-between align-items-center mb-3">
                <h2 className="h5 mb-0">Utläst text</h2>
                {shown && (
                  <span className={`badge ${confidenceClass(shown.averageConfidence)}`}>
                    Säkerhet {formatConfidence(shown.averageConfidence)}
                  </span>
                )}
              </div>

              {error && <div className="alert alert-danger">{error}</div>}
              {!shown && !error && !loading && (
                <p className="text-secondary mb-0">
                  Välj en bild och tryck på Läs ut text. Texten läses med Azure Content
                  Understanding (prebuilt-read).
                </p>
              )}
              {loading && <p className="text-secondary mb-0">Analyserar bilden…</p>}

              {shown && (
                <div className="border rounded p-3 bg-body-tertiary" style={{ whiteSpace: 'pre-wrap' }}>
                  {shown.text}
                </div>
              )}
            </div>
          </div>
        </div>
      </div>
    </>
  );
};

export default HandwritingPanel;
