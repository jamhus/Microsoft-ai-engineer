import { useState } from 'react';
import { formatAccount, formatMoney } from '../../helpers/invoiceFormat';
import type { Invoice, InvoiceAnalysisResult, SaveResult } from '../../models/invoiceTypes';

type Notice = { kind: 'success' | 'info' | 'danger'; text: string };

interface Props {
  /** Uploads the file for analysis. Rejects with an Error whose message is shown to the user. */
  onAnalyze: (file: File) => Promise<InvoiceAnalysisResult>;
  /** Saves an analysed invoice. Rejects with an Error whose message is shown to the user. */
  onSave: (invoice: Invoice) => Promise<SaveResult>;
  /** Opens the full invoice (the panel owns the modal). */
  onShowDetails: (invoice: Invoice) => void;
}

const errorText = (e: unknown, fallback: string): string => (e instanceof Error ? e.message : fallback);

/** Upload → analyse → review → save. All server calls go through the props from the panel. */
const InvoiceAnalyzer = ({ onAnalyze, onSave, onShowDetails }: Props) => {
  const [file, setFile] = useState<File | null>(null);
  const [analyzing, setAnalyzing] = useState(false);
  const [analysis, setAnalysis] = useState<InvoiceAnalysisResult | null>(null);
  const [saving, setSaving] = useState(false);
  const [notice, setNotice] = useState<Notice | null>(null);

  const analyze = async () => {
    if (!file) return;
    setAnalyzing(true);
    setAnalysis(null);
    setNotice(null);
    try {
      setAnalysis(await onAnalyze(file));
    } catch (e) {
      setNotice({ kind: 'danger', text: errorText(e, 'Analysen misslyckades.') });
    } finally {
      setAnalyzing(false);
    }
  };

  const save = async () => {
    if (analysis?.outcome !== 'Ok' || !analysis.invoice.id) return;
    setSaving(true);
    setNotice(null);
    try {
      setNotice(await onSave(analysis.invoice));
    } catch (e) {
      setNotice({ kind: 'danger', text: errorText(e, 'Det gick inte att spara.') });
    } finally {
      setSaving(false);
    }
  };

  const inv = analysis?.invoice;

  return (
    <>
      <div className="card mb-4">
        <div className="card-body">
          <h2 className="h5">Analysera en svensk faktura</h2>
          <p className="text-secondary">
            Ladda upp en faktura som PDF, PNG eller JPG. Filen analyseras och sparas aldrig; bara de
            utlästa uppgifterna kan sparas.
          </p>
          <div className="d-flex flex-wrap gap-2 align-items-center">
            <input
              type="file"
              className="form-control w-auto flex-grow-1"
              accept="application/pdf,image/png,image/jpeg"
              onChange={(e) => {
                setFile(e.target.files?.[0] ?? null);
                setAnalysis(null);
                setNotice(null);
              }}
            />
            <button
              className="btn btn-primary"
              disabled={!file || analyzing}
              onClick={() => void analyze()}
            >
              {analyzing ? (
                <>
                  <span className="spinner-border spinner-border-sm me-2" aria-hidden="true" />
                  Analyserar…
                </>
              ) : (
                <>
                  <i className="bi bi-search me-2" aria-hidden="true" />
                  Analysera
                </>
              )}
            </button>
          </div>
        </div>
      </div>

      {notice && (
        <div className={`alert alert-${notice.kind}`} role="alert">
          {notice.text}
        </div>
      )}

      {analysis && inv && (
        <div className="card mb-4">
          <div className="card-body">
            <div className="d-flex flex-wrap justify-content-between align-items-start gap-2 mb-3">
              <div>
                <h2 className="h5 mb-1">
                  {inv.supplierName ?? 'Okänd leverantör'} · {inv.invoiceNumber ?? 'utan nummer'}
                </h2>
                <span
                  className={`badge ${analysis.outcome === 'Ok' ? 'text-bg-success' : 'text-bg-warning'}`}
                >
                  {analysis.outcome === 'Ok' ? 'Godkänd' : 'Behöver granskas'}
                </span>
              </div>
              <div className="d-flex gap-2">
                <button className="btn btn-outline-secondary" onClick={() => onShowDetails(inv)}>
                  <i className="bi bi-eye me-2" aria-hidden="true" />
                  Visa alla uppgifter
                </button>
                <button
                  className="btn btn-success"
                  disabled={analysis.outcome !== 'Ok' || !inv.id || saving}
                  onClick={() => void save()}
                >
                  {saving ? (
                    <span className="spinner-border spinner-border-sm me-2" aria-hidden="true" />
                  ) : (
                    <i className="bi bi-save me-2" aria-hidden="true" />
                  )}
                  Spara
                </button>
              </div>
            </div>

            {analysis.issues.length > 0 && (
              <div className="alert alert-warning">
                <div className="fw-semibold mb-1">Att granska</div>
                <ul className="mb-0">
                  {analysis.issues.map((issue) => (
                    <li key={issue}>{issue}</li>
                  ))}
                </ul>
              </div>
            )}
            {analysis.outcome !== 'Ok' && (
              <p className="text-secondary small">Bara godkända fakturor kan sparas.</p>
            )}

            <dl className="row mb-0">
              <dt className="col-sm-3 fw-normal text-secondary">{inv.paymentAccountType ?? 'Betalkonto'}</dt>
              <dd className="col-sm-9">{formatAccount(inv.paymentAccountType, inv.paymentAccount)}</dd>
              <dt className="col-sm-3 fw-normal text-secondary">OCR</dt>
              <dd className="col-sm-9">{inv.ocr ?? '–'}</dd>
              <dt className="col-sm-3 fw-normal text-secondary">Fakturaid</dt>
              <dd className="col-sm-9">{inv.id ?? '–'}</dd>
              <dt className="col-sm-3 fw-normal text-secondary">Rader</dt>
              <dd className="col-sm-9">{inv.lines.length}</dd>
              <dt className="col-sm-3 fw-normal text-secondary">Att betala</dt>
              <dd className="col-sm-9 fw-semibold">{formatMoney(inv.total, inv.currency)}</dd>
            </dl>
          </div>
        </div>
      )}
    </>
  );
};

export default InvoiceAnalyzer;
