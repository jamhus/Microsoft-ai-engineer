// Mirrors Workbench.Contracts/Invoices (camelCase JSON, enums as strings, DateOnly as yyyy-MM-dd).

export type PaymentAccountType = 'Bankgiro' | 'Plusgiro';
export type InvoiceOutcome = 'Ok' | 'NeedsReview';

export interface InvoiceLine {
  description: string | null;
  quantity: number | null;
  unit: string | null;
  unitPrice: number | null;
  taxRate: number | null;
  amount: number | null;
}

export interface VatSummaryRow {
  rate: number;
  base: number;
  vatAmount: number;
}

export interface Invoice {
  id: string | null;
  supplierName: string | null;
  supplierOrgNumber: string | null;
  supplierVatNumber: string | null;
  supplierAddress: string | null;
  customerName: string | null;
  invoiceNumber: string | null;
  invoiceDate: string | null;
  dueDate: string | null;
  paymentTerms: string | null;
  paymentAccountType: PaymentAccountType | null;
  paymentAccount: string | null;
  ocr: string | null;
  currency: string;
  subTotal: number | null;
  totalTax: number | null;
  total: number | null;
  vatSummary: VatSummaryRow[];
  lines: InvoiceLine[];
}

export interface InvoiceAnalysisResult {
  outcome: InvoiceOutcome;
  invoice: Invoice;
  issues: string[];
}

export interface StoredInvoice {
  id: string;
  savedAt: string;
  invoice: Invoice;
}

export interface InvoiceListResponse {
  invoices: StoredInvoice[];
}

/** Outcome of saving an invoice, shown to the user by the analyzer. */
export interface SaveResult {
  kind: 'success' | 'info';
  text: string;
}
