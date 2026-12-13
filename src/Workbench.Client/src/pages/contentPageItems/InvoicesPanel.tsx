import { useCallback, useEffect, useState } from 'react';
import InvoiceAnalyzer from './InvoiceAnalyzer';
import InvoiceModal from './InvoiceModal';
import { formatAccount, formatMoney, formatSavedAt, readError } from '../../helpers/invoiceFormat';
import type {
  Invoice,
  InvoiceAnalysisResult,
  InvoiceListResponse,
  SaveResult,
  StoredInvoice,
} from '../../models/invoiceTypes';

/** Owns the server calls, the saved-invoices table and the detail modal. */
const InvoicesPanel = () => {
  const [stored, setStored] = useState<StoredInvoice[] | null>(null);
  const [listError, setListError] = useState<string | null>(null);
  const [selected, setSelected] = useState<Invoice | null>(null);
  // Bumping this re-runs the list fetch below (after a save, or on "Uppdatera").
  const [reloadKey, setReloadKey] = useState(0);

  // Fetch the saved invoices. State is only set once the answer arrives, and a superseded or
  // unmounted request is aborted so it can never overwrite newer state.
  useEffect(() => {
    const controller = new AbortController();
    const load = async () => {
      try {
        const response = await fetch('/api/invoices', { signal: controller.signal });
        if (!response.ok) throw new Error(await readError(response));
        const body: InvoiceListResponse = await response.json();
        setStored(body.invoices);
        setListError(null);
      } catch (e) {
        if (controller.signal.aborted) return;
        setListError(e instanceof Error ? e.message : 'Kunde inte hämta fakturor.');
      }
    };
    void load();
    return () => controller.abort();
  }, [reloadKey]);

  const closeModal = useCallback(() => setSelected(null), []);

  const analyzeInvoice = async (file: File): Promise<InvoiceAnalysisResult> => {
    const form = new FormData();
    form.append('file', file);
    const response = await fetch('/api/invoices/analyze', { method: 'POST', body: form });
    if (!response.ok) throw new Error(await readError(response));
    return response.json();
  };

  const saveInvoice = async (invoice: Invoice): Promise<SaveResult> => {
    const response = await fetch('/api/invoices', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(invoice),
    });
    if (response.status === 409) {
      return { kind: 'info', text: 'Fakturan finns redan sparad (samma betalkonto och OCR).' };
    }
    if (!response.ok) throw new Error(await readError(response));
    setReloadKey((k) => k + 1);
    return { kind: 'success', text: 'Fakturan sparades.' };
  };

  return (
    <>
      <InvoiceAnalyzer
        onAnalyze={analyzeInvoice}
        onSave={saveInvoice}
        onShowDetails={setSelected}
      />

      <div className="card">
        <div className="card-body">
          <div className="d-flex justify-content-between align-items-center mb-3">
            <h2 className="h5 mb-0">Sparade fakturor</h2>
            <button
              className="btn btn-sm btn-outline-secondary"
              onClick={() => setReloadKey((k) => k + 1)}
            >
              <i className="bi bi-arrow-clockwise me-1" aria-hidden="true" />
              Uppdatera
            </button>
          </div>
          {listError && <div className="alert alert-danger">{listError}</div>}
          {!listError && stored === null && <p className="text-secondary mb-0">Hämtar…</p>}
          {stored && stored.length === 0 && (
            <p className="text-secondary mb-0">
              Inga sparade fakturor än. Analysera en faktura och spara den.
            </p>
          )}
          {stored && stored.length > 0 && (
            <div className="table-responsive">
              <table className="table table-hover align-middle mb-0">
                <thead>
                  <tr>
                    <th>Leverantör</th>
                    <th>Fakturanr</th>
                    <th>Datum</th>
                    <th>Förfaller</th>
                    <th>Betalkonto</th>
                    <th>OCR</th>
                    <th className="text-end">Totalt</th>
                    <th>Sparad</th>
                  </tr>
                </thead>
                <tbody>
                  {stored.map((s) => (
                    <tr
                      key={s.id}
                      role="button"
                      style={{ cursor: 'pointer' }}
                      onClick={() => setSelected(s.invoice)}
                    >
                      <td>{s.invoice.supplierName ?? '–'}</td>
                      <td>{s.invoice.invoiceNumber ?? '–'}</td>
                      <td>{s.invoice.invoiceDate ?? '–'}</td>
                      <td>{s.invoice.dueDate ?? '–'}</td>
                      <td>
                        {s.invoice.paymentAccountType === 'Bankgiro' ? 'BG ' : 'PG '}
                        {formatAccount(s.invoice.paymentAccountType, s.invoice.paymentAccount)}
                      </td>
                      <td>{s.invoice.ocr ?? '–'}</td>
                      <td className="text-end">{formatMoney(s.invoice.total, s.invoice.currency)}</td>
                      <td className="text-secondary small">{formatSavedAt(s.savedAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>

      {selected && <InvoiceModal invoice={selected} onClose={closeModal} />}
    </>
  );
};

export default InvoicesPanel;
