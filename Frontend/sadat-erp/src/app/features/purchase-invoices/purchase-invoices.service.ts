import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiClient, DownloadedFile } from '../../core/api/api-client';
import {
  LastPurchasePrice,
  PurchaseInvoiceDetails,
  PurchaseLinesPreview,
  PurchaseProduct,
  SavePurchaseInvoice,
  SupplierLookup,
  SupplierNumberUse,
} from './purchase-invoices.models';

export const PURCHASE_INVOICES_PATH = 'purchase-invoices';

/** The API calls of screens 22 and 23 (contract M6 §2.1, §2.2, §2.6, §2.9). */
@Injectable({ providedIn: 'root' })
export class PurchaseInvoicesService {
  private readonly api = inject(ApiClient);

  get(id: number): Observable<PurchaseInvoiceDetails> {
    return this.api.get<PurchaseInvoiceDetails>(`${PURCHASE_INVOICES_PATH}/${id}`);
  }

  /** Saves a new draft: no stock, no entry, no number. */
  add(body: SavePurchaseInvoice): Observable<unknown> {
    return this.api.post(PURCHASE_INVOICES_PATH, body);
  }

  /** Replaces a draft, its lines as a whole. */
  update(id: number, body: SavePurchaseInvoice, rowVersion: string): Observable<unknown> {
    return this.api.put(`${PURCHASE_INVOICES_PATH}/${id}`, { ...body, rowVersion });
  }

  /** Really deletes a draft (D164). */
  remove(id: number): Observable<unknown> {
    return this.api.delete(`${PURCHASE_INVOICES_PATH}/${id}`);
  }

  // ---- What the form asks while it is filled -----------------------------------------------------

  /** The supplier's latest invoice with this paper number, other than `exceptId`; null when none. */
  supplierNumberUse(supplierId: number, number: string, exceptId: number | null): Observable<SupplierNumberUse | null> {
    return this.api
      .get<SupplierNumberUse | null>(`${PURCHASE_INVOICES_PATH}/supplier-number`, { supplierId, number, exceptId })
      .pipe(map((use) => use ?? null));
  }

  /** Products never bought are left out. */
  lastPrices(productIds: readonly number[]): Observable<readonly LastPurchasePrice[]> {
    return this.api.get<readonly LastPurchasePrice[]>(`${PURCHASE_INVOICES_PATH}/last-prices`, { productIds: productIds.join(',') });
  }

  /** `Purchase` = the active ones; `Any` = the list's filter. `includeId` is listed whatever the search. */
  suppliers(purpose: 'Purchase' | 'Any', search: string, includeId: number | null = null): Observable<readonly SupplierLookup[]> {
    return this.api.get<readonly SupplierLookup[]>('lookups/suppliers', { purpose, search, includeId });
  }

  products(search: string): Observable<readonly PurchaseProduct[]> {
    return this.api.get<readonly PurchaseProduct[]>('lookups/products', { purpose: 'Purchase', search });
  }

  /** The VAT rate a new invoice starts with (D10). */
  vatRate(): Observable<number> {
    return this.api.get<{ readonly vatRate: number }>('lookups/vat-rate').pipe(map(({ vatRate }) => vatRate));
  }

  // ---- Lines from Excel (§2.6) -------------------------------------------------------------------

  linesTemplate(): Observable<DownloadedFile> {
    return this.api.download(`${PURCHASE_INVOICES_PATH}/lines/template`);
  }

  /** Reads the file; saves nothing. */
  readLines(file: File): Observable<PurchaseLinesPreview> {
    const body = new FormData();
    body.append('file', file, file.name);
    return this.api.post<PurchaseLinesPreview>(`${PURCHASE_INVOICES_PATH}/lines/import`, body);
  }
}
