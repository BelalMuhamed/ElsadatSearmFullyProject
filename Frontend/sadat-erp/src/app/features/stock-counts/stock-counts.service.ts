import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient, DownloadedFile } from '../../core/api/api-client';
import { ImportPreview, ImportResult } from '../../shared/import';
import { CountProduct, SaveStockCountLine, StartedCount, StockCount } from './stock-counts.models';

const counts = 'stock-counts';

/** The API calls of screen 34 (contract M4 §2.7). */
@Injectable({ providedIn: 'root' })
export class StockCountsService {
  private readonly api = inject(ApiClient);

  /** Starts a count and freezes the warehouse (D127). */
  start(warehouseId: number): Observable<StartedCount> {
    return this.api.post<StartedCount>(counts, { warehouseId });
  }

  get(id: number): Observable<StockCount> {
    return this.api.get<StockCount>(`${counts}/${id}`);
  }

  /** Saves the changed lines → the count as it is now. */
  save(id: number, lines: readonly SaveStockCountLine[]): Observable<StockCount> {
    return this.api.put<StockCount>(`${counts}/${id}/lines`, { lines });
  }

  /** Adds a product the warehouse has no stock line for. */
  add(id: number, productId: number): Observable<StockCount> {
    return this.api.post<StockCount>(`${counts}/${id}/lines`, { productId });
  }

  /** Sets the stock to what was counted; the number is null when the net difference is zero. */
  approve(id: number): Observable<{ readonly journalEntryNumber: string | null }> {
    return this.api.post(`${counts}/${id}/approve`);
  }

  cancel(id: number, reason: string): Observable<unknown> {
    return this.api.post(`${counts}/${id}/cancel`, { reason });
  }

  /** The sheet to count on (A4), without the book quantities. */
  sheet(id: number): Observable<DownloadedFile> {
    return this.api.download(`${counts}/${id}/sheet`);
  }

  products(search: string): Observable<readonly CountProduct[]> {
    return this.api.get<readonly CountProduct[]>('lookups/products', { purpose: 'Any', search });
  }

  // ---- Import ------------------------------------------------------------------------------------

  template(id: number): Observable<DownloadedFile> {
    return this.api.download(`${counts}/${id}/import/template`);
  }

  /** Reads the file; nothing is saved (D61). */
  preview(id: number, file: File): Observable<ImportPreview> {
    return this.api.post<ImportPreview>(`${counts}/${id}/import/preview`, upload(file));
  }

  import(id: number, file: File): Observable<ImportResult> {
    return this.api.post<ImportResult>(`${counts}/${id}/import`, upload(file));
  }

  errors(id: number, file: File): Observable<DownloadedFile> {
    return this.api.downloadPost(`${counts}/${id}/import/errors`, upload(file));
  }
}

function upload(file: File): FormData {
  const body = new FormData();
  body.append('file', file, file.name);
  return body;
}
