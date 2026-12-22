import { useState } from 'react';
import CodeBlock from '../../components/CodeBlock';
import { readError } from '../../helpers/invoiceFormat';
import type { ImageSafetyResult as Result } from '../../models/imageSafetyTypes';
import ImageSafetyResult from './ImageSafetyResult';

/** Analyses the prepared image with a custom Content Understanding image analyzer. */
const ImageSafetyPanel = () => {
  const [loading, setLoading] = useState(false);
  const [result, setResult] = useState<Result | null>(null);
  const [error, setError] = useState<string | null>(null);

  const analyze = async () => {
    setLoading(true);
    setResult(null);
    setError(null);
    try {
      const response = await fetch('/api/content/image-safety', { method: 'POST' });
      if (!response.ok) throw new Error(await readError(response));
      setResult(await response.json());
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Det gick inte att analysera bilden.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="row g-4">
      <div className="col-12 col-lg-6 d-flex flex-column gap-3">
        <img
          src="/api/content/image-safety/sample"
          alt="En person arbetar med händerna vid elmätare i ett öppet skåp"
          className="img-fluid rounded border"
        />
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
              <i className="bi bi-eye me-2" aria-hidden="true" />
              Analysera bild
            </>
          )}
        </button>
      </div>

      <div className="col-12 col-lg-6">
        {error && <div className="alert alert-danger">{error}</div>}
        {!result && !error && (
          <p className="text-secondary">
            {loading
              ? 'Content Understanding tittar på bilden…'
              : 'Vad ser AI:n, och vad kan vara farligt?'}
          </p>
        )}
        {result && <ImageSafetyResult result={result} />}
      </div>

      {result && (
        <details className="col-12">
          <summary className="text-secondary">Visa JSON</summary>
          <div className="mt-2">
            <CodeBlock code={JSON.stringify(result, null, 2)} language="json" />
          </div>
        </details>
      )}
    </div>
  );
};

export default ImageSafetyPanel;
