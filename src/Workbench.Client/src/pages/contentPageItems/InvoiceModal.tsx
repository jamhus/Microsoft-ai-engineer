import { useEffect } from 'react';
import { formatAccount, formatMoney, formatNumber } from '../../helpers/invoiceFormat';
import type { Invoice } from '../../models/invoiceTypes';

interface Props {
  invoice: Invoice;
  onClose: () => void;
}

const Field = ({ label, value }: { label: string; value: string | null }) => (
  <div className="col-12 col-md-6 col-lg-4">
    <div className="small text-secondary">{label}</div>
    <div className="text-break">{value || '–'}</div>
  </div>
);

/** Bootstrap modal markup driven by React state (only the Bootstrap CSS is loaded, no JS bundle). */
const InvoiceModal = ({ invoice, onClose }: Props) => {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onClose();
    };
    document.addEventListener('keydown', onKey);
    document.body.classList.add('modal-open');
    return () => {
      document.removeEventListener('keydown', onKey);
      document.body.classList.remove('modal-open');
    };
  }, [onClose]);

  const money = (v: number | null) => formatMoney(v, invoice.currency);

  return (
    <>
      <div
        className="modal d-block"
        tabIndex={-1}
        role="dialog"
        aria-modal="true"
        aria-labelledby="invoice-modal-title"
        onClick={onClose}
      >
        <div
          className="modal-dialog modal-xl modal-dialog-scrollable"
          onClick={(e) => e.stopPropagation()}
        >
          <div className="modal-content">
            <div className="modal-header">
              <h5 className="modal-title" id="invoice-modal-title">
                Faktura {invoice.invoiceNumber ?? ''} · {invoice.supplierName ?? ''}
              </h5>
              <button type="button" className="btn-close" aria-label="Stäng" onClick={onClose} />
            </div>
            <div className="modal-body">
              <div className="row g-3 mb-4">
                <Field label="Leverantör" value={invoice.supplierName} />
                <Field label="Organisationsnummer" value={invoice.supplierOrgNumber} />
                <Field label="Momsregistreringsnummer" value={invoice.supplierVatNumber} />
                <Field label="Leverantörens adress" value={invoice.supplierAddress} />
                <Field label="Kund" value={invoice.customerName} />
                <Field label="Fakturanummer" value={invoice.invoiceNumber} />
                <Field label="Fakturadatum" value={invoice.invoiceDate} />
                <Field label="Förfallodatum" value={invoice.dueDate} />
                <Field label="Betalningsvillkor" value={invoice.paymentTerms} />
                <Field
                  label={invoice.paymentAccountType ?? 'Betalkonto'}
                  value={formatAccount(invoice.paymentAccountType, invoice.paymentAccount)}
                />
                <Field label="OCR-nummer" value={invoice.ocr} />
                <Field label="Fakturaid" value={invoice.id} />
              </div>

              <h6>Rader</h6>
              <div className="table-responsive mb-4">
                <table className="table table-sm align-middle">
                  <thead>
                    <tr>
                      <th>Beskrivning</th>
                      <th className="text-end">Antal</th>
                      <th>Enhet</th>
                      <th className="text-end">À-pris</th>
                      <th className="text-end">Moms</th>
                      <th className="text-end">Belopp</th>
                    </tr>
                  </thead>
                  <tbody>
                    {invoice.lines.map((l, i) => (
                      <tr key={i}>
                        <td>{l.description ?? '–'}</td>
                        <td className="text-end">{formatNumber(l.quantity)}</td>
                        <td>{l.unit ?? ''}</td>
                        <td className="text-end">{money(l.unitPrice)}</td>
                        <td className="text-end">{l.taxRate === null ? '–' : `${l.taxRate} %`}</td>
                        <td className="text-end">{money(l.amount)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div className="row g-4">
                <div className="col-12 col-lg-7">
                  <h6>Momssammanställning</h6>
                  <table className="table table-sm">
                    <thead>
                      <tr>
                        <th>Momssats</th>
                        <th className="text-end">Underlag</th>
                        <th className="text-end">Moms</th>
                      </tr>
                    </thead>
                    <tbody>
                      {invoice.vatSummary.map((v) => (
                        <tr key={v.rate}>
                          <td>{v.rate} %</td>
                          <td className="text-end">{money(v.base)}</td>
                          <td className="text-end">{money(v.vatAmount)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                <div className="col-12 col-lg-5">
                  <h6>Summor</h6>
                  <dl className="row mb-0">
                    <dt className="col-6 fw-normal text-secondary">Delsumma</dt>
                    <dd className="col-6 text-end">{money(invoice.subTotal)}</dd>
                    <dt className="col-6 fw-normal text-secondary">Moms</dt>
                    <dd className="col-6 text-end">{money(invoice.totalTax)}</dd>
                    <dt className="col-6">Att betala</dt>
                    <dd className="col-6 text-end fw-semibold">{money(invoice.total)}</dd>
                  </dl>
                </div>
              </div>
            </div>
            <div className="modal-footer">
              <button type="button" className="btn btn-secondary" onClick={onClose}>
                Stäng
              </button>
            </div>
          </div>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  );
};

export default InvoiceModal;
