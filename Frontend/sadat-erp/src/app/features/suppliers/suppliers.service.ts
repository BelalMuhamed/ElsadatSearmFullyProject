import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiClient, DownloadedFile } from '../../core/api/api-client';
import { ImportPreview, ImportResult, ImportSource } from '../../shared/import';
import { RegionChoice } from '../../shared/regions/region-choice';
import { SaveSupplier, SupplierDetails, SupplierPhoneOwner } from './suppliers.models';

const suppliers = 'suppliers';

/** The review of a suppliers' opening-balances file, with what its valid rows add up to. */
export interface SupplierBalancePreview extends ImportPreview {
  /** What they owe us. */
  readonly totalOwes: number;
  /** What we owe them. */
  readonly totalCredit: number;
}

/** The confirmed file and the entry it was posted in. */
export interface SupplierBalanceResult extends ImportResult {
  readonly journalEntryNumber: string | null;
}

/** The API calls of screens 28 and 29 and their imports (contract M5 §2.2, §2.4). */
@Injectable({ providedIn: 'root' })
export class SuppliersService {
  private readonly api = inject(ApiClient);

  get(id: number): Observable<SupplierDetails> {
    return this.api.get<SupplierDetails>(`${suppliers}/${id}`);
  }

  /** Answers the new supplier's id. */
  add(body: SaveSupplier): Observable<number> {
    return this.api.post<{ id: number }>(suppliers, body).pipe(map(({ id }) => id));
  }

  update(id: number, body: SaveSupplier): Observable<unknown> {
    return this.api.put(`${suppliers}/${id}`, body);
  }

  deactivate(id: number): Observable<unknown> {
    return this.api.post(`${suppliers}/${id}/deactivate`);
  }

  activate(id: number): Observable<unknown> {
    return this.api.post(`${suppliers}/${id}/activate`);
  }

  /** Who has this phone, apart from supplier `exceptId`; null when nobody. */
  phoneOwner(phone: string, exceptId?: number): Observable<SupplierPhoneOwner | null> {
    return this.api.get<SupplierPhoneOwner | null>(`${suppliers}/phone-owner`, { phone, exceptId }).pipe(map((owner) => owner ?? null));
  }

  /** Active governorates and cities, plus the one the form holds. */
  regions(includeCityId?: number | null): Observable<readonly RegionChoice[]> {
    return this.api.get<readonly RegionChoice[]>('lookups/regions', { includeCityId });
  }

  /** The suppliers file (D60–D62). */
  readonly import: ImportSource = this.source(`${suppliers}/import`);

  /** The opening balances file; the suppliers must already be there (D154). */
  readonly openingBalances = this.source<SupplierBalancePreview, SupplierBalanceResult>(`${suppliers}/opening-balances/import`);

  private source<P extends ImportPreview, R extends ImportResult>(path: string) {
    return {
      template: (): Observable<DownloadedFile> => this.api.download(`${path}/template`),
      preview: (file: File): Observable<P> => this.api.post<P>(`${path}/preview`, upload(file)),
      import: (file: File): Observable<R> => this.api.post<R>(path, upload(file)),
      errors: (file: File): Observable<DownloadedFile> => this.api.downloadPost(`${path}/errors`, upload(file)),
    };
  }
}

function upload(file: File): FormData {
  const body = new FormData();
  body.append('file', file, file.name);
  return body;
}
