import { useEffect, useState } from 'react';
import CodeBlock from '../../components/CodeBlock';
import { readError } from '../../helpers/invoiceFormat';
import type { SsmlResponse } from '../../models/speechTypes';

/**
 * Shows the prepared SSML story (read-only) and speaks it with Azure Speech. The audio is
 * fetched on click, played in a media player and never stored.
 */
const TextToSpeechPanel = () => {
  const [ssml, setSsml] = useState<string | null>(null);
  const [audioUrl, setAudioUrl] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    const load = async () => {
      try {
        const response = await fetch('/api/speech/ssml', {
          signal: controller.signal,
        });
        if (!response.ok) throw new Error(await readError(response));
        const body: SsmlResponse = await response.json();
        setSsml(body.ssml);
      } catch (e) {
        if (controller.signal.aborted) return;
        setError(e instanceof Error ? e.message : 'Det gick inte att hämta SSML.');
      }
    };
    void load();
    return () => controller.abort();
  }, []);

  // Release the previous audio blob when it is replaced and when the panel closes.
  useEffect(() => {
    return () => {
      if (audioUrl) URL.revokeObjectURL(audioUrl);
    };
  }, [audioUrl]);

  const speak = async () => {
    setLoading(true);
    setError(null);
    try {
      const response = await fetch('/api/speech/synthesize', {
        method: 'POST',
      });
      if (!response.ok) throw new Error(await readError(response));
      setAudioUrl(URL.createObjectURL(await response.blob()));
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Det gick inte att skapa ljudet.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="card">
      <div className="card-body d-flex flex-column gap-3">
        <div>
          <h2 className="h5 mb-1">SSML</h2>
          <p className="text-secondary small mb-0">
            Jane läser berättelsen med sin naturliga röst och spelar flickan med en ljusare ton.
            Pappan har en egen röst (Davis). Ingen engelsk röst stödjer <code>role</code>, så
            rollerna görs med två röster och <code>mstts:express-as</code>-stilar.
          </p>
        </div>

        {ssml === null ? (
          <p className="text-secondary mb-0">Hämtar SSML…</p>
        ) : (
          <CodeBlock code={ssml} language="markup" />
        )}

        <div className="d-flex align-items-center gap-3">
          <button
            className="btn btn-primary flex-shrink-0"
            disabled={loading || ssml === null}
            onClick={() => void speak()}
          >
            {loading ? (
              <>
                <span className="spinner-border spinner-border-sm me-2" aria-hidden="true" />
                Skapar ljud…
              </>
            ) : (
              <>
                <i className="bi bi-volume-up me-2" aria-hidden="true" />
                Speak out
              </>
            )}
          </button>

          {audioUrl && (
            <audio key={audioUrl} controls autoPlay src={audioUrl} className="flex-grow-1" />
          )}
        </div>

        {error && <div className="alert alert-danger mb-0">{error}</div>}
      </div>
    </div>
  );
};

export default TextToSpeechPanel;
