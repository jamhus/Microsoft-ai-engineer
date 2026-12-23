import { useEffect, useRef, useState } from 'react';
import { readImageStream } from '../helpers/imageStream';
import { readError } from '../helpers/invoiceFormat';
import { CHANGE_ENVIRONMENT_URL, IMAGE_SAMPLE_URL } from '../models/imageStudioConstants';
import type { ImageFrame } from '../models/imageStudioTypes';

/** Moves the prepared car to new surroundings with a gpt-image model, showing previews as they arrive. */
const ImageStudioPage = () => {
  const [busy, setBusy] = useState(false);
  const [frame, setFrame] = useState<ImageFrame | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Leaving the page stops a running request.
  const controller = useRef<AbortController | null>(null);
  useEffect(() => {
    const running = controller;
    return () => running.current?.abort();
  }, []);

  const changeEnvironment = async () => {
    setBusy(true);
    setError(null);
    controller.current = new AbortController();
    try {
      const response = await fetch(CHANGE_ENVIRONMENT_URL, {
        method: 'POST',
        signal: controller.current.signal,
      });
      if (!response.ok) throw new Error(await readError(response));
      await readImageStream(response, setFrame);
    } catch (e) {
      // A preview is not a result, so it is removed if the finished image never came.
      setFrame((current) => (current?.preview ? null : current));
      setError(e instanceof Error ? e.message : 'Det gick inte att skapa bilden.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div>
      <h1 className="h4 mb-1">Image Studio</h1>
      <p className="text-secondary">
        Byt omgivning runt en färdig bil med en bildmodell (gpt-image-2). Det tar ungefär en halv
        minut, och under tiden visas förhandsbilder.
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
              <div>
                <button
                  className="btn btn-primary"
                  disabled={busy}
                  onClick={() => void changeEnvironment()}
                >
                  {busy ? (
                    <>
                      <span className="spinner-border spinner-border-sm me-2" aria-hidden="true" />
                      Byter miljö…
                    </>
                  ) : (
                    <>
                      <i className="bi bi-image me-2" aria-hidden="true" />
                      Byt miljö
                    </>
                  )}
                </button>
              </div>
              {error && <div className="alert alert-danger mb-0">{error}</div>}
            </div>
          </div>
        </div>

        <div className="col-12 col-xl-6">
          <div className="card h-100">
            <div className="card-body d-flex flex-column gap-3">
              <h2 className="h5 mb-0">Ny miljö</h2>
              {busy && (
                <p className="text-secondary mb-0">
                  {frame?.preview
                    ? `Förhandsbild ${frame.preview}. Modellen fortsätter förbättra bilden…`
                    : 'Bildmodellen arbetar…'}
                </p>
              )}
              {!frame && !busy && (
                <p className="text-secondary mb-0">
                  Tryck på Byt miljö. Bilen ska se likadan ut, bara omgivningen ändras.
                </p>
              )}
              {frame && (
                <img
                  src={`data:image/png;base64,${frame.image}`}
                  alt="Bilen i ny miljö"
                  className="img-fluid rounded border"
                />
              )}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};

export default ImageStudioPage;
