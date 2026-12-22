import { IsoDay } from '../../shared/ui/date/days';

/** Draft (editable, no number) or posted (`JournalEntryStatus`, contract M3 §1.4). */
export type JournalStatus = 'Draft' | 'Posted';

/** A manual entry's kind (`ManualJournalType`): «مصروفات تشغيل» / «تسوية» / «قيد افتتاحي». */
export type ManualType = 'OperatingExpenses' | 'Adjustment' | 'Opening';

/** Where an entry came from (`JournalSourceType`); `Manual` is screen 38. */
export type JournalSource =
  | 'Manual'
  | 'SalesInvoice'
  | 'SalesReturn'
  | 'PurchaseInvoice'
  | 'PurchaseReturn'
  | 'Receipt'
  | 'Payment'
  | 'Expense'
  | 'Payroll'
  | 'EmployeeLoan'
  | 'Custody'
  | 'StockCount'
  | 'OpeningStock'
  | 'OpeningBalance'
  | 'Gifts';

/** Another entry this one points to (its reversal, or the entry it reverses). */
export interface JournalEntryRef {
  readonly id: number;
  readonly entryNumber: string | null;
}

/** The document a line or an entry opens (D78): `JournalEntry` for a manual one. */
export interface JournalLink {
  readonly kind: string;
  readonly id: string;
}

/** A row of the entries list (`GET /api/journal-entries`, contract M3 §2.3). */
export interface JournalEntryRow {
  readonly id: number;
  /** Null for a draft (the number is taken when it is posted). */
  readonly entryNumber: string | null;
  readonly entryDate: IsoDay;
  readonly status: JournalStatus;
  readonly source: JournalSource | null;
  readonly sourceName: string | null;
  readonly manualType: ManualType | null;
  readonly manualTypeName: string | null;
  readonly description: string;
  readonly referenceNo: string | null;
  /** The debit side's total. */
  readonly total: number;
  /** Only means something for a draft. */
  readonly isBalanced: boolean;
  readonly createdByName: string | null;
  readonly postedByName: string | null;
  readonly postedAt: string | null;
  readonly reversedBy: JournalEntryRef | null;
  readonly reversalOf: JournalEntryRef | null;
  readonly link: JournalLink | null;
}

/** A saved line of an entry. */
export interface JournalLine {
  readonly id: number;
  readonly accountId: number;
  readonly accountCode: string;
  readonly accountName: string;
  readonly description: string | null;
  readonly debit: number;
  readonly credit: number;
}

/** Screen 38's entry (`GET /api/journal-entries/{id}`); every `canX: false` comes with its reason. */
export interface JournalEntryDetail {
  readonly id: number;
  readonly entryNumber: string | null;
  readonly entryDate: IsoDay;
  readonly status: JournalStatus;
  readonly source: JournalSource | null;
  readonly manualType: ManualType | null;
  readonly referenceNo: string | null;
  readonly description: string;
  readonly lines: readonly JournalLine[];
  readonly totalDebit: number;
  readonly totalCredit: number;
  readonly difference: number;
  readonly canEdit: boolean;
  readonly canPost: boolean;
  readonly postBlockedReason: string | null;
  readonly canReverse: boolean;
  readonly reverseBlockedReason: string | null;
  readonly reversedBy: JournalEntryRef | null;
  readonly reversalOf: JournalEntryRef | null;
  readonly link: JournalLink | null;
  readonly createdByName: string | null;
  readonly createdAt: string;
  readonly postedByName: string | null;
  readonly postedAt: string | null;
  readonly rowVersion: string;
}

/** A line as the screen sends it: one side only, the other 0. */
export interface JournalLineRequest {
  readonly accountId: number | null;
  readonly description: string | null;
  readonly debit: number;
  readonly credit: number;
}

/** `POST /api/journal-entries` (and `PUT` with `rowVersion`); `post: true` saves and posts at once. */
export interface SaveJournalEntry {
  readonly entryDate: IsoDay | null;
  readonly manualType: ManualType | null;
  readonly referenceNo: string | null;
  readonly description: string;
  readonly lines: readonly JournalLineRequest[];
  readonly post: boolean;
}

/** What a save, a post or a reversal answers. */
export interface SavedJournalEntry {
  readonly id: number;
  readonly entryNumber: string | null;
}

/** Most lines in one entry (`ManualJournalRules.MaxLines`). */
export const MAX_JOURNAL_LINES = 200;
/** Longest reversal reason (`ManualJournalRules.ReasonMaxLength`). */
export const REVERSE_REASON_MAX = 200;
export const DESCRIPTION_MAX = 500;
export const LINE_DESCRIPTION_MAX = 250;
export const REFERENCE_MAX = 50;

/** Server answers the screen shows somewhere other than a toast. */
export const JournalErrors = {
  notDraft: 'Journal.NotDraft',
  unbalanced: 'Journal.Unbalanced',
  tooFewLines: 'Journal.TooFewLines',
} as const;
