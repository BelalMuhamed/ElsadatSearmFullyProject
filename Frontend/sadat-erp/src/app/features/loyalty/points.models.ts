import { PagedResult } from '../../core/api/api.models';

/** Why points moved (`LoyaltyReason`); M7 and M12 add theirs with the documents that write them. */
export type LoyaltyReason = 'OpeningBalance' | 'InvoiceConfirmed' | 'InvoiceCancelled';

/** Only a posted entry changed the balance. */
export type LoyaltyEntryStatus = 'Posted' | 'Pending' | 'Cancelled';

/** One line of the points tab (contract M5 §2.1). */
export interface PointsEntry {
  readonly id: number;
  readonly date: string;
  readonly reason: LoyaltyReason;
  readonly reasonName: string;
  readonly sourceNumber: string;
  /** The other side of a transfer. */
  readonly counterpartName: string | null;
  readonly note: string | null;
  /** Signed. */
  readonly points: number;
  readonly status: LoyaltyEntryStatus;
  readonly balanceAfter: number | null;
}

/** `GET /api/customers/{id}/points`, and the plumbers' the same. */
export interface PointsHistoryPage {
  /** The balance now, whatever the period. */
  readonly points: number;
  /** What invoices gave in the period, less what cancelled ones took back. */
  readonly fromInvoices: number;
  readonly entries: PagedResult<PointsEntry>;
}
