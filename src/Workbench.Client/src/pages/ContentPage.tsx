import { useState } from 'react';
import InvoicesPanel from './contentPageItems/InvoicesPanel';

type Mode = 'invoices' | 'handwriting';

const MODES: { value: Mode; label: string; icon: string }[] = [
  { value: 'invoices', label: 'Svenska fakturor', icon: 'bi-receipt' },
  { value: 'handwriting', label: 'Handskrift', icon: 'bi-pen' },
];

const ContentPage = () => {
  const [mode, setMode] = useState<Mode>('invoices');

  return (
    <div>
      <h1 className="h4 mb-1">Content</h1>
      <p className="text-secondary">
        Läs ut innehåll ur dokument: avancerade svenska fakturor (Document Intelligence) och
        handskrift (Content Understanding).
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

      {mode === 'invoices' ? (
        <InvoicesPanel />
      ) : (
        <div className="card">
          <div className="card-body text-secondary">
            Handskriftsläget byggs i nästa delsteg (5e).
          </div>
        </div>
      )}
    </div>
  );
};

export default ContentPage;
