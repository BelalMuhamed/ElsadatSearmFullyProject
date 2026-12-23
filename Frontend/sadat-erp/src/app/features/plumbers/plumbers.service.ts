import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { ImportSource } from '../../shared/import';
import { RegionChoice } from '../../shared/regions/region-choice';
import { PlumberAccountResult, PlumberDetails, PlumberPhoneOwner, SavePlumber } from './plumbers.models';

const plumbers = 'plumbers';

/** The API calls of the plumbers list, their file (screen 46) and their import (contract M5 §2.3, §2.4). */
@Injectable({ providedIn: 'root' })
export class PlumbersService {
  private readonly api = inject(ApiClient);

  get(id: number): Observable<PlumberDetails> {
    return this.api.get<PlumberDetails>(`${plumbers}/${id}`);
  }

  /** Answers the new plumber's id. */
  add(body: SavePlumber): Observable<number> {
    return this.api.post<{ id: number }>(plumbers, body).pipe(map(({ id }) => id));
  }

  update(id: number, body: SavePlumber): Observable<unknown> {
    return this.api.put(`${plumbers}/${id}`, body);
  }

  createAccount(id: number): Observable<unknown> {
    return this.api.post(`${plumbers}/${id}/account`);
  }

  /** Logins for the picked plumbers, with what happened to each (D163). */
  createAccounts(ids: readonly number[]): Observable<readonly PlumberAccountResult[]> {
    return this.api.post<readonly PlumberAccountResult[]>(`${plumbers}/accounts`, { ids });
  }

  /** The server wants a reason when the plumber has a login. */
  deactivate(id: number, reason: string | null): Observable<unknown> {
    return this.api.post(`${plumbers}/${id}/deactivate`, { reason });
  }

  activate(id: number): Observable<unknown> {
    return this.api.post(`${plumbers}/${id}/activate`);
  }

  /** Who has this phone, apart from plumber `exceptId`; null when nobody. */
  phoneOwner(phone: string, exceptId?: number): Observable<PlumberPhoneOwner | null> {
    return this.api.get<PlumberPhoneOwner | null>(`${plumbers}/phone-owner`, { phone, exceptId }).pipe(map((owner) => owner ?? null));
  }

  /** Active governorates and cities, plus the one the form holds. */
  regions(includeCityId?: number | null): Observable<readonly RegionChoice[]> {
    return this.api.get<readonly RegionChoice[]>('lookups/regions', { includeCityId });
  }

  /** The plumbers file (D60–D62). */
  readonly import: ImportSource = {
    template: () => this.api.download(`${plumbers}/import/template`),
    preview: (file) => this.api.post(`${plumbers}/import/preview`, upload(file)),
    import: (file) => this.api.post(`${plumbers}/import`, upload(file)),
    errors: (file) => this.api.downloadPost(`${plumbers}/import/errors`, upload(file)),
  };
}

function upload(file: File): FormData {
  const body = new FormData();
  body.append('file', file, file.name);
  return body;
}
