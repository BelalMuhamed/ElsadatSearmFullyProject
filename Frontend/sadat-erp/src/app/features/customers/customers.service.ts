import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiClient, DownloadedFile } from '../../core/api/api-client';
import { ImportPreview, ImportResult, ImportSource } from '../../shared/import';
import { RegionChoice } from '../../shared/regions/region-choice';
import { CustomerDetails, GeneralDiscounts, PhoneOwner, SaveCustomer } from './customers.models';

const customers = 'customers';

/** The review of an opening-balances file, with what its valid rows add up to. */
export interface OpeningBalancePreview extends ImportPreview {
  readonly totalOwes: number;
  readonly totalCredit: number;
  readonly totalPoints: number;
}

/** The confirmed file; the entry's number is null when the rows held points only. */
export interface OpeningBalanceResult extends ImportResult {
  readonly journalEntryNumber: string | null;
}

/** The API calls of screens 26 and 27 and their imports (contract M5 §2.1, §2.4, §2.5). */
@Injectable({ providedIn: 'root' })
export class CustomersService {
  private readonly api = inject(ApiClient);

  get(id: number): Observable<CustomerDetails> {
    return this.api.get<CustomerDetails>(`${customers}/${id}`);
  }

  /** Answers the new customer's id. */
  add(body: SaveCustomer): Observable<number> {
    return this.api.post<{ id: number }>(customers, body).pipe(map(({ id }) => id));
  }

  update(id: number, body: SaveCustomer): Observable<unknown> {
    return this.api.put(`${customers}/${id}`, body);
  }

  suspend(id: number, reason: string): Observable<unknown> {
    return this.api.post(`${customers}/${id}/suspend`, { reason });
  }

  reactivate(id: number): Observable<unknown> {
    return this.api.post(`${customers}/${id}/reactivate`);
  }

  /** Who has this phone, apart from customer `exceptId`; null when nobody. */
  phoneOwner(phone: string, exceptId?: number): Observable<PhoneOwner | null> {
    return this.api.get<PhoneOwner | null>(`${customers}/phone-owner`, { phone, exceptId }).pipe(map((owner) => owner ?? null));
  }

  generalDiscounts(): Observable<GeneralDiscounts> {
    return this.api.get<GeneralDiscounts>('lookups/general-discounts');
  }

  /** Active governorates and cities, plus the one the form holds. */
  regions(includeCityId?: number | null): Observable<readonly RegionChoice[]> {
    return this.api.get<readonly RegionChoice[]>('lookups/regions', { includeCityId });
  }

  /** The customers file (D60–D62). */
  readonly import: ImportSource = this.source(`${customers}/import`);

  /** The opening balances file; the customers must already be there (D154). */
  readonly openingBalances = this.source<OpeningBalancePreview, OpeningBalanceResult>(`${customers}/opening-balances/import`);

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
