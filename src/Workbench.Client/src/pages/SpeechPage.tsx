import { useState } from 'react';
import TextToSpeechPanel from './speechPageItems/TextToSpeechPanel';

type Mode = 'stt' | 'tts';

const MODES: { value: Mode; label: string; icon: string }[] = [
  { value: 'stt', label: 'Speech to text', icon: 'bi-mic' },
  { value: 'tts', label: 'Text to speech', icon: 'bi-volume-up' },
];

const SpeechPage = () => {
  const [mode, setMode] = useState<Mode>('tts');

  return (
    <div>
      <h1 className="h4 mb-1">Speech</h1>
      <p className="text-secondary">
        Tal till text med strukturerad extraktion och ett lokalt verktygsanrop, samt text till tal med
        SSML.
      </p>

      <div className="btn-group mb-4" role="group" aria-label="Läge">
        {MODES.map((m) => (
          <button
            key={m.value}
            type="button"
            className={`btn ${mode === m.value ? 'btn-primary' : 'btn-outline-secondary'}`}
            onClick={() => setMode(m.value)}
          >
            <i className={`bi ${m.icon} me-2`} aria-hidden="true" />
            {m.label}
          </button>
        ))}
      </div>

      {mode === 'tts' ? (
        <TextToSpeechPanel />
      ) : (
        <div className="alert alert-secondary">
          Gränssnittet för tal till text byggs i nästa steg. API:et finns redan:{' '}
          <code>POST /api/speech/analyze-call</code>.
        </div>
      )}
    </div>
  );
};

export default SpeechPage;
