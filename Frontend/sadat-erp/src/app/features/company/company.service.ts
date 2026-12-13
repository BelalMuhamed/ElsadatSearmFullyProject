import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';
import { CompanyDetails, CompanyProfile, Paper } from './company.models';

const path = 'company-profile';

/** The API calls on the company's details (contract M2 §2.2). */
@Injectable({ providedIn: 'root' })
export class CompanyService {
  private readonly api = inject(ApiClient);

  get(): Observable<CompanyProfile> {
    return this.api.get<CompanyProfile>(path);
  }

  /** Saves over the version that was read; answers the saved details and their new version. */
  update(details: CompanyDetails, vatRate: number, rowVersion: string): Observable<CompanyProfile> {
    return this.api.put<CompanyProfile>(path, { ...details, vatRate, rowVersion });
  }

  /** The logo that prints: the uploaded one, or the original. */
  logo(): Observable<Blob> {
    return this.api.download(`${path}/logo`).pipe(map((file) => file.blob));
  }

  /** A PNG, JPEG or WEBP picture up to 10 MB; answers the details with their new version. */
  setLogo(file: File): Observable<CompanyProfile> {
    const body = new FormData();
    body.append('file', file, file.name);
    return this.api.put<CompanyProfile>(`${path}/logo`, body);
  }

  /** Back to the original logo. */
  removeLogo(): Observable<CompanyProfile> {
    return this.api.delete<CompanyProfile>(`${path}/logo`);
  }

  /** A whole page printed with `details` (not saved yet), as a PNG. */
  preview(details: CompanyDetails, paper: Paper): Observable<Blob> {
    return this.api.downloadPost(`${path}/preview?paper=${paper}`, details).pipe(map((file) => file.blob));
  }
}
