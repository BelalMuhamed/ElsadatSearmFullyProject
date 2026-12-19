/** The server's `StockCountStatus`. */
export type StockCountStatus = 'InProgress' | 'Approved' | 'Cancelled';

/** A row of the counts list, newest first (contract M4 §2.7). */
export interface StockCountRow {
  readonly id: number;
  /** `CNT-0013`. */
  readonly number: string;
  readonly warehouseName: string;
  readonly status: StockCountStatus;
  readonly startedAt: string;
  readonly startedBy: string | null;
  readonly approvedAt: string | null;
  readonly lineCount: number;
  readonly differenceCount: number;
  /** At cost; null without `Inventory.Stock.ViewCost`. */
  readonly netDifferenceValue: number | null;
}

/** One product of a count, as it is saved. */
export interface StockCountLine {
  readonly productId: number;
  readonly code: string;
  readonly name: string;
  /** The balance when the count started; nothing moves until it ends (D127). */
  readonly bookQuantity: number;
  /** Null = not counted yet. */
  readonly countedQuantity: number | null;
  /** Null without `Inventory.Stock.ViewCost`. */
  readonly unitCost: number | null;
  readonly note: string | null;
}

/** A count with its whole sheet (screen 34). */
export interface StockCount {
  readonly id: number;
  readonly number: string;
  readonly warehouseId: number;
  readonly warehouseName: string;
  readonly status: StockCountStatus;
  readonly startedAt: string;
  readonly startedBy: string | null;
  readonly approvedAt: string | null;
  readonly approvedBy: string | null;
  readonly cancelledAt: string | null;
  readonly cancelledBy: string | null;
  readonly cancelReason: string | null;
  readonly journalEntryId: number | null;
  readonly journalEntryNumber: string | null;
  /** Running, and I may fill it in and cancel it (D151). */
  readonly canCount: boolean;
  readonly lines: readonly StockCountLine[];
}

/** A line as it is on the sheet now; both values replace the saved ones. */
export interface SaveStockCountLine {
  readonly productId: number;
  readonly countedQuantity: number | null;
  readonly note: string | null;
}

/** A count just started. */
export interface StartedCount {
  readonly id: number;
  readonly number: string;
}

/** A product to add to the sheet (`GET /api/lookups/products?purpose=Any`). */
export interface CountProduct {
  readonly id: number;
  readonly code: string;
  readonly name: string;
  readonly isActive: boolean;
}

/** The longest note and cancel reason the server takes. */
export const countTextMaxLength = 300;

export const countStatuses: Readonly<Record<StockCountStatus, { readonly label: string; readonly tone: 'warn' | 'ok' | 'bad' }>> = {
  InProgress: { label: $localize`:@@stockCounts.inProgress:جاري`, tone: 'warn' },
  Approved: { label: $localize`:@@stockCounts.approved:معتمد`, tone: 'ok' },
  Cancelled: { label: $localize`:@@stockCounts.cancelled:ملغي`, tone: 'bad' },
};
