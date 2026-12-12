import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiClient, DownloadedFile } from '../../core/api/api-client';
import { Names } from '../../shared/forms/names';
import { ImportPreview, ImportResult } from '../../shared/import';
import { Governorate } from './regions.models';

const path = 'regions';

/** The API calls on governorates and cities (contract M2 §2.1). */
@Injectable({ providedIn: 'root' })
export class RegionsService {
  private readonly api = inject(ApiClient);

  /** Every governorate with its cities, stopped ones too, by name. */
  list(): Observable<readonly Governorate[]> {
    return this.api.get<readonly Governorate[]>(path);
  }

  /** Answers the new governorate's id. */
  addGovernorate(names: Names): Observable<number> {
    return this.api.post<{ id: number }>(`${path}/governorates`, names).pipe(map(({ id }) => id));
  }

  updateGovernorate(id: number, names: Names): Observable<unknown> {
    return this.api.put(`${path}/governorates/${id}`, names);
  }

  /** Stops a governorate (its cities leave the pick lists) or brings it back. */
  setGovernorateActive(id: number, active: boolean): Observable<unknown> {
    return this.api.post(`${path}/governorates/${id}/${active ? 'activate' : 'deactivate'}`);
  }

  removeGovernorate(id: number): Observable<unknown> {
    return this.api.delete(`${path}/governorates/${id}`);
  }

  /** Answers the new city's id. */
  addCity(governorateId: number, names: Names): Observable<number> {
    return this.api.post<{ id: number }>(`${path}/governorates/${governorateId}/cities`, names).pipe(map(({ id }) => id));
  }

  updateCity(id: number, names: Names): Observable<unknown> {
    return this.api.put(`${path}/cities/${id}`, names);
  }

  setCityActive(id: number, active: boolean): Observable<unknown> {
    return this.api.post(`${path}/cities/${id}/${active ? 'activate' : 'deactivate'}`);
  }

  removeCity(id: number): Observable<unknown> {
    return this.api.delete(`${path}/cities/${id}`);
  }

  // ---- Import (cities only, D102) --------------------------------------------------------------

  importTemplate(): Observable<DownloadedFile> {
    return this.api.download(`${path}/import/template`);
  }

  /** Reads the file; nothing is saved (D61). */
  importPreview(file: File): Observable<ImportPreview> {
    return this.api.post<ImportPreview>(`${path}/import/preview`, upload(file));
  }

  /** Adds the file's valid rows (D62). */
  importFile(file: File): Observable<ImportResult> {
    return this.api.post<ImportResult>(`${path}/import`, upload(file));
  }

  /** The file's rows with errors, each with why. */
  importErrors(file: File): Observable<DownloadedFile> {
    return this.api.downloadPost(`${path}/import/errors`, upload(file));
  }
}

function upload(file: File): FormData {
  const body = new FormData();
  body.append('file', file, file.name);
  return body;
}
