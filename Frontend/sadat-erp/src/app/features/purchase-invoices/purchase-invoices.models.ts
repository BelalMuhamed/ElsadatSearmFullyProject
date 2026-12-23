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
  readonly totalAmount: number;
  /** The warehouses that received it; empty for a draft. */
  readonly warehouses: readonly string[];
  readonly status: PurchaseInvoiceStatus;
  readonly cancelPending: boolean;
  readonly lastChangeBy: string | null;
  readonly lastChangeAt: string;
}

/** The tiles: they follow the supplier, warehouse and period, not the status or the search. */
export interface PurchaseInvoiceSummary {
  readonly draft: { readonly count: number; readonly total: number };
  readonly confirmed: { readonly count: number; readonly total: number };
  readonly cancelPending: { readonly count: number };
  readonly cancelled: { readonly count: number };
}

export interface PurchaseInvoiceList {
  readonly invoices: PagedResult<PurchaseInvoiceRow>;
  readonly summary: PurchaseInvoiceSummary;
}

/** A line of `GET /api/purchase-invoices/{id}`, what the form reads of it. */
export interface PurchaseInvoiceLine {
  readonly id: number;
  readonly productId: number;
  readonly productCode: string;
  readonly productName: string;
  readonly productIsActive: boolean;
  readonly quantity: number;
  readonly unitPrice: number;
  readonly discountType: DiscountType | null;
  readonly discountValue: number | null;
}

/** `GET /api/purchase-invoices/{id}`, what the form reads of it; the details page adds the rest (M6-S6). */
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
  readonly note: string | null;
  readonly lines: readonly PurchaseInvoiceLine[];
  readonly actions: { readonly canEdit: boolean; readonly editBlockedReason: string | null; readonly canDelete: boolean };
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

/** The draft was confirmed, or deleted, by someone else. */
export const PurchaseErrors = { notDraft: 'Purchase.NotDraft', notFound: 'Purchase.NotFound' } as const;
