import { useEffect, useState } from 'react';
import CodeBlock from '../components/CodeBlock';
import { readError } from '../helpers/invoiceFormat';
import {
  LANGUAGE_ACTIONS,
  LANGUAGE_PII_URL,
  LANGUAGE_SAMPLE_URL,
} from '../models/languageConstants';
import type {
  LanguageAction,
  LanguageResult,
  LanguageSampleResponse,
  PiiResult,
} from '../models/languageTypes';
import PiiPanel from './aiLanguagePageItems/PiiPanel';

/** Azure Translator on prepared Arabic text: translate (meaning) vs transliterate (script). */
const AiLanguagePage = () => {
  const [text, setText] = useState<string | null>(null);
  const [piiText, setPiiText] = useState<string | null>(null);
  const [busy, setBusy] = useState<LanguageAction | null>(null);
  const [results, setResults] = useState<Partial<Record<LanguageAction, LanguageResult>>>({});
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    const load = async () => {
      try {
        const response = await fetch(LANGUAGE_SAMPLE_URL, { signal: controller.signal });
        if (!response.ok) throw new Error(await readError(response));
        const body: LanguageSampleResponse = await response.json();
        setText(body.text);
        setPiiText(body.piiText);
      } catch (e) {
        if (controller.signal.aborted) return;
        setError(e instanceof Error ? e.message : 'Det gick inte att hämta texten.');
      }
    };
    void load();
    return () => controller.abort();
  }, []);

  const run = async (action: LanguageAction) => {
    setBusy(action);
    setError(null);
    try {
      const response = await fetch(LANGUAGE_ACTIONS[action].url, { method: 'POST' });
      if (!response.ok) throw new Error(await readError(response));
      const result: LanguageResult = await response.json();
      setResults((previous) => ({ ...previous, [action]: result }));
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Anropet misslyckades.');
    } finally {
      setBusy(null);
    }
  };

  const detectPii = async (): Promise<PiiResult> => {
    const response = await fetch(LANGUAGE_PII_URL, { method: 'POST' });
    if (!response.ok) throw new Error(await readError(response));
    return response.json();
  };

  return (
    <div>
      <h1 className="h4 mb-1">AI Language</h1>
      <p className="text-secondary">
        Azure Translator på en färdig arabisk text: översättning ändrar språket, translitterering ändrar
        bara skriften. Därunder letar Azure AI Language efter personuppgifter. Svaren kommer från
        tjänsterna, inget är förskrivet.
      </p>

      <div className="card mb-4">
        <div className="card-body">
          <h2 className="h5 mb-3">Arabisk text</h2>
          <div className="display-5 mb-3" dir="rtl" lang="ar">
            {text ?? '…'}
          </div>
          <div className="d-flex flex-wrap gap-2">
            {(Object.keys(LANGUAGE_ACTIONS) as LanguageAction[]).map((action) => (
              <button
                key={action}
                className="btn btn-primary"
                disabled={busy !== null || text === null}
                onClick={() => void run(action)}
              >
                {busy === action ? (
                  <>
                    <span className="spinner-border spinner-border-sm me-2" aria-hidden="true" />
                    {LANGUAGE_ACTIONS[action].busy}
                  </>
                ) : (
                  <>
                    <i className={`bi ${LANGUAGE_ACTIONS[action].icon} me-2`} aria-hidden="true" />
                    {LANGUAGE_ACTIONS[action].button}
                  </>
                )}
              </button>
            ))}
          </div>
          {error && <div className="alert alert-danger mt-3 mb-0">{error}</div>}
        </div>
      </div>

      <div className="row g-4">
        {(Object.keys(LANGUAGE_ACTIONS) as LanguageAction[]).map((action) => {
          const result = results[action];
          return (
            <div className="col-12 col-xl-6" key={action}>
              <div className="card h-100">
                <div className="card-body d-flex flex-column gap-3">
                  <div>
                    <h2 className="h5 mb-1">{LANGUAGE_ACTIONS[action].title}</h2>
                    <p className="text-secondary small mb-0">{LANGUAGE_ACTIONS[action].hint}</p>
                  </div>
                  {result ? (
                    <>
                      <div className="display-6">{result.result}</div>
                      <div>
                        <div className="text-secondary small mb-1">Svar från tjänsten</div>
                        <CodeBlock code={result.rawResponse} language="json" />
                      </div>
                    </>
                  ) : (
                    <p className="text-secondary mb-0">Tryck på knappen för att anropa tjänsten.</p>
                  )}
                </div>
              </div>
            </div>
          );
        })}
      </div>

      <PiiPanel text={piiText} detect={detectPii} />
    </div>
  );
};

export default AiLanguagePage;
