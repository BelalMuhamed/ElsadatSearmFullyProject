import { Tone } from '../../shared/ui/tones';
import { PurchaseInvoiceFilter, PurchaseInvoiceStatus } from './purchase-invoices.models';

/** The chip of each status; a confirmed invoice with a waiting cancel request has its own. */
export const purchaseStatusLooks: Readonly<Record<PurchaseInvoiceFilter, { readonly label: string; readonly tone: Tone }>> = {
  Draft: { label: $localize`:@@journal.draft:مسودة`, tone: 'neu' },
  Confirmed: { label: $localize`:@@purchase.confirmed:مؤكدة`, tone: 'ok' },
  CancelPending: { label: $localize`:@@approvals.type.cancel:طلب إلغاء`, tone: 'warn' },
  Cancelled: { label: $localize`:@@purchase.cancelled:ملغاة`, tone: 'bad' },
};

export function purchaseLook(status: PurchaseInvoiceStatus, cancelPending: boolean): (typeof purchaseStatusLooks)[PurchaseInvoiceFilter] {
  return purchaseStatusLooks[cancelPending ? 'CancelPending' : status];
}
