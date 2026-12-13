import { useEffect, useState } from 'react';
import { readError } from '../helpers/invoiceFormat';
import {
  CHECKERBOARD_STYLE,
  IMAGE_ACTIONS,
  IMAGE_SAMPLE_URL,
} from '../models/imageStudioConstants';
import type { ImageAction, ImageResult } from '../models/imageStudioTypes';

/** Edits the prepared car photo with a gpt-image model: new surroundings, or no background. */
const ImageStudioPage = () => {
  const [busy, setBusy] = useState<ImageAction | null>(null);
  const [result, setResult] = useState<ImageResult | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Release the previous image blob when it is replaced and when the page closes.
  useEffect(() => {
    return () => {
      if (result) URL.revokeObjectURL(result.url);
    };
  }, [result]);

  const run = async (action: ImageAction) => {
    setBusy(action);
    setError(null);
    try {
      const response = await fetch(IMAGE_ACTIONS[action].url, { method: 'POST' });
      if (!response.ok) throw new Error(await readError(response));
      setResult({ action, url: URL.createObjectURL(await response.blob()) });
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Det gick inte att skapa bilden.');
    } finally {
      setBusy(null);
    }
  };

  return (
    <div>
      <h1 className="h4 mb-1">Image Studio</h1>
      <p className="text-secondary">
        Redigera en färdig bil med en bildmodell (gpt-image-2): byt omgivning, eller ta bort
        bakgrunden till en transparent PNG. Varje bild tar ungefär en halv minut.
      </p>

      <div className="row g-4">
        <div className="col-12 col-xl-6">
          <div className="card h-100">
            <div className="card-body d-flex flex-column gap-3">
              <h2 className="h5 mb-0">Original</h2>
              <img
                src={IMAGE_SAMPLE_URL}
                alt="Bilen före redigering"
                className="img-fluid rounded border"
              />
              <div className="d-flex flex-wrap gap-2">
                {(Object.keys(IMAGE_ACTIONS) as ImageAction[]).map((action) => (
                  <button
                    key={action}
                    className="btn btn-primary"
                    disabled={busy !== null}
                    onClick={() => void run(action)}
                  >
                    {busy === action ? (
                      <>
                        <span
                          className="spinner-border spinner-border-sm me-2"
                          aria-hidden="true"
                        />
                        {IMAGE_ACTIONS[action].busy}
                      </>
                    ) : (
                      <>
                        <i
                          className={`bi ${action === 'environment' ? 'bi-image' : 'bi-scissors'} me-2`}
                          aria-hidden="true"
                        />
                        {action === 'environment' ? 'Byt miljö' : 'Ta bort bakgrund'}
                      </>
                    )}
                  </button>
                ))}
              </div>
              {error && <div className="alert alert-danger mb-0">{error}</div>}
            </div>
          </div>
        </div>

        <div className="col-12 col-xl-6">
          <div className="card h-100">
            <div className="card-body d-flex flex-column gap-3">
              <h2 className="h5 mb-0">
                {result ? IMAGE_ACTIONS[result.action].title : 'Resultat'}
              </h2>
              {busy && <p className="text-secondary mb-0">Bildmodellen arbetar…</p>}
              {!result && !busy && (
                <p className="text-secondary mb-0">
                  Välj en åtgärd till vänster. Bilen ska se likadan ut, bara omgivningen ändras.
                </p>
              )}
              {result && (
                <div
                  className="rounded border"
                  style={result.action === 'background' ? CHECKERBOARD_STYLE : undefined}
                >
                  <img
                    src={result.url}
                    alt={IMAGE_ACTIONS[result.action].title}
                    className="img-fluid d-block"
                  />
                </div>
              )}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};

export default ImageStudioPage;
