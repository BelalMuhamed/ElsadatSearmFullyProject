import { PagedResult } from '../../core/api/api.models';
import { ImportPreview } from '../../shared/import';
import { IsoDay } from '../../shared/ui/date/days';

/** Where an invoice stands. A draft has no number and changed nothing yet (D164). */
export type PurchaseInvoiceStatus = 'Draft' | 'Confirmed' | 'Cancelled';

/** The list's status filter; the four never overlap. */
export type PurchaseInvoiceFilter = 'Draft' | 'Confirmed' | 'CancelPending' | 'Cancelled';

export type DiscountType = 'Percent' | 'Amount';

/** A row of the invoices list (`GET /api/purchase-invoices`, contract M6 §2.1). */
export interface PurchaseInvoiceRow {
  readonly id: number;
  /** Null while it is a draft. */
  readonly number: string | null;
  readonly supplierId: number;
  readonly supplierName: string;
  readonly supplierInvoiceNumber: string | null;
  /** The date on the supplier's paper, or the day it was entered. */
  readonly date: IsoDay;
  /** Null without the prices permission (D174). */
  readonly totalAmount: number | null;
  /** The warehouses that received it; empty for a draft. */
  readonly warehouses: readonly string[];
  readonly status: PurchaseInvoiceStatus;
  readonly cancelPending: boolean;
  readonly lastChangeBy: string | null;
  readonly lastChangeAt: string;
}

/** The tiles: they follow the supplier, warehouse and period, not the status or the search. */
export interface PurchaseInvoiceSummary {
  /** `total` is null without the prices permission (D174). */
  readonly draft: { readonly count: number; readonly total: number | null };
  readonly confirmed: { readonly count: number; readonly total: number | null };
  readonly cancelPending: { readonly count: number };
  readonly cancelled: { readonly count: number };
}

export interface PurchaseInvoiceList {
  readonly invoices: PagedResult<PurchaseInvoiceRow>;
  readonly summary: PurchaseInvoiceSummary;
}

/** A line of `GET /api/purchase-invoices/{id}`. Every amount is null without the prices permission (D174). */
export interface PurchaseInvoiceLine {
  readonly id: number;
  readonly productId: number;
  readonly productCode: string;
  readonly productName: string;
  readonly productIsActive: boolean;
  readonly quantity: number;
  readonly unitPrice: number | null;
  readonly discountType: DiscountType | null;
  readonly discountValue: number | null;
  readonly discountAmount: number | null;
  /** After the line's discount, before the invoice's. */
  readonly lineTotal: number | null;
  /** Where it was received; empty for a draft. */
  readonly receipts: readonly { readonly warehouseId: number; readonly warehouseName: string; readonly quantity: number }[];
}

/** What happened to an invoice, in the timeline. */
export type PurchaseEvent = 'Created' | 'Edited' | 'Confirmed' | 'CancelRequested' | 'CancelRejected' | 'Cancelled';

/** What I may do now, and why not; the reason is already in my language. */
export interface PurchaseInvoiceActions {
  readonly canEdit: boolean;
  readonly editBlockedReason: string | null;
  readonly canDelete: boolean;
  readonly deleteBlockedReason: string | null;
  readonly canConfirm: boolean;
  readonly confirmBlockedReason: string | null;
  readonly canCancel: boolean;
  readonly cancelBlockedReason: string | null;
  readonly canRequestCancel: boolean;
  readonly requestCancelBlockedReason: string | null;
}

/** `GET /api/purchase-invoices/{id}` (contract M6 §2.4). Every amount is null without the prices permission (D174). */
export interface PurchaseInvoiceDetails {
  readonly id: number;
  readonly number: string | null;
  readonly supplier: { readonly id: number; readonly name: string; readonly phone: string; readonly isActive: boolean };
  readonly supplierInvoiceNumber: string | null;
  readonly supplierInvoiceDate: IsoDay | null;
  readonly date: IsoDay;
  readonly status: PurchaseInvoiceStatus;
  readonly discountType: DiscountType | null;
  readonly discountValue: number | null;
  readonly vatRate: number;
  readonly linesTotal: number | null;
  readonly discountAmount: number | null;
  readonly vatAmount: number | null;
  readonly totalAmount: number | null;
  readonly note: string | null;
  readonly cancelReason: string | null;
  /** The cancel request that waits for an answer. */
  readonly cancelPending: { readonly reason: string; readonly requestedBy: string | null; readonly requestedAt: string } | null;
  readonly lines: readonly PurchaseInvoiceLine[];
  readonly entries: readonly {
    readonly number: string;
    readonly date: IsoDay;
    readonly description: string;
    readonly link: { readonly kind: string; readonly id: string };
  }[];
  readonly timeline: readonly { readonly event: PurchaseEvent; readonly at: string; readonly by: string | null; readonly note: string | null }[];
  readonly actions: PurchaseInvoiceActions;
  readonly rowVersion: string;
}

/** What `POST` takes; `PUT` adds the `rowVersion`. The server computes every amount. */
export interface SavePurchaseInvoice {
  readonly supplierId: number | null;
  readonly supplierInvoiceNumber: string | null;
  readonly supplierInvoiceDate: IsoDay | null;
  readonly discountType: DiscountType | null;
  readonly discountValue: number | null;
  readonly vatRate: number | null;
  readonly note: string | null;
  readonly lines: readonly SavePurchaseLine[];
}

export interface SavePurchaseLine {
  readonly productId: number;
  readonly quantity: number | null;
  readonly unitPrice: number | null;
  readonly discountType: DiscountType | null;
  readonly discountValue: number | null;
}

// ---- Receiving (screen 24, contract M6 §2.3) -----------------------------------------------------

/** How much of a line a warehouse receives. */
export interface PurchaseReceipt {
  readonly lineId: number;
  readonly warehouseId: number;
  readonly quantity: number;
}

/** A product in a warehouse before and after the receipt. */
export interface PurchaseStockChange {
  readonly productId: number;
  readonly incoming: number;
  readonly quantityBefore: number;
  readonly quantityAfter: number;
  readonly avgCostBefore: number;
  readonly avgCostAfter: number;
}

/** What confirming with this split would do. Nothing is written. */
export interface PurchaseConfirmPreview {
  readonly isComplete: boolean;
  readonly warehouses: readonly {
    readonly warehouseId: number;
    readonly warehouseName: string;
    readonly keepers: readonly string[];
    /** Deactivated, or under a count. */
    readonly blockedReason: string | null;
    readonly products: readonly PurchaseStockChange[];
  }[];
  /** Only once every line has its warehouses. */
  readonly entry: {
    readonly lines: readonly { readonly accountName: string; readonly note: string | null; readonly debit: number | null; readonly credit: number | null }[];
    readonly totalDebit: number;
    readonly totalCredit: number;
  } | null;
  readonly duplicateOf: SupplierNumberUse | null;
}

export interface ConfirmedPurchase {
  readonly id: number;
  readonly number: string;
  readonly journalEntryNumber: string;
}

/** A warehouse's receipt slip, without prices (`GET …/{id}/receipts/{warehouseId}`); a product is on one row. */
export interface PurchaseReceiptSlip {
  readonly invoiceId: number;
  readonly number: string;
  readonly warehouseId: number;
  readonly warehouseName: string;
  readonly supplierName: string;
  readonly supplierInvoiceNumber: string | null;
  readonly confirmedAt: string;
  readonly confirmedBy: string | null;
  readonly isCancelled: boolean;
  readonly totalQuantity: number;
  readonly lines: readonly { readonly productId: number; readonly productCode: string; readonly productName: string; readonly quantity: number }[];
}

/** A supplier to pick (`GET /api/lookups/suppliers`). */
export interface SupplierLookup {
  readonly id: number;
  readonly name: string;
  readonly phone: string;
  /** Above zero we owe them; null without `Purchases.Suppliers.ViewBalance`. */
  readonly balance: number | null;
}

/** A product to buy (`GET /api/lookups/products?purpose=Purchase`). */
export interface PurchaseProduct {
  readonly id: number;
  readonly code: string;
  readonly name: string;
}

/** The supplier's latest invoice with the same paper number (D168): a warning, never a refusal. */
export interface SupplierNumberUse {
  readonly id: number;
  readonly number: string | null;
  readonly date: IsoDay;
  readonly status: PurchaseInvoiceStatus;
}

/** What a product last cost, before any discount, from any supplier. */
export interface LastPurchasePrice {
  readonly productId: number;
  readonly unitPrice: number;
  readonly date: IsoDay;
}

/** A valid row of the lines file. */
export interface ImportedPurchaseLine {
  readonly productId: number;
  readonly productCode: string;
  readonly productName: string;
  readonly quantity: number;
  readonly unitPrice: number;
  readonly discountPercent: number | null;
}

/** The read lines file: the usual review, and the valid rows as lines. Nothing was saved (§2.6). */
export interface PurchaseLinesPreview extends ImportPreview {
  readonly lines: readonly ImportedPurchaseLine[];
}

/** The server's limits (`PurchaseInvoice`). */
export const MAX_PURCHASE_LINES = 500;
export const SUPPLIER_NUMBER_MAX = 50;
export const PURCHASE_NOTE_MAX = 500;
export const CANCEL_REASON_MAX = 500;

/** The draft was confirmed, or deleted, by someone else. */
export const PurchaseErrors = { notDraft: 'Purchase.NotDraft', notFound: 'Purchase.NotFound' } as const;
