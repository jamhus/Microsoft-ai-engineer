import type { PaymentAccountType } from '../models/invoiceTypes';

export const formatMoney = (value: number | null, currency = 'SEK'): string =>
  value === null
    ? '–'
    : new Intl.NumberFormat('sv-SE', { style: 'currency', currency }).format(value);

export const formatNumber = (value: number | null): string =>
  value === null ? '–' : new Intl.NumberFormat('sv-SE').format(value);

/** Bankgiro 12345678 → 1234-5678, Plusgiro 4821073 → 482107-3 (digits are stored without dashes). */
export const formatAccount = (type: PaymentAccountType | null, digits: string | null): string => {
  if (!type || !digits) return '–';
  if (type === 'Bankgiro') return `${digits.slice(0, -4)}-${digits.slice(-4)}`;
  return `${digits.slice(0, -1)}-${digits.slice(-1)}`;
};

export const formatSavedAt = (iso: string): string =>
  new Date(iso).toLocaleString('sv-SE', { dateStyle: 'short', timeStyle: 'short' });

/** Pulls a readable message out of a FastEndpoints / ASP.NET error response. */
export const readError = async (response: Response): Promise<string> => {
  try {
    const body = await response.json();
    const general: string[] | undefined = body?.errors?.generalErrors;
    if (general?.length) return general.join(' ');
    if (typeof body?.message === 'string') return body.message;
  } catch {
    // not JSON; fall through
  }
  return `Begäran misslyckades (${response.status}).`;
};
