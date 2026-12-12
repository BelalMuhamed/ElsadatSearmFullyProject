import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, InjectionToken, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiResult } from './api.models';

/**
 * Where the API is served from. `/api` on the same host: the dev server proxies it to the local
 * API (`proxy.conf.json`), and the deployed app is served next to it.
 */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', { factory: () => '/api' });

/** Query values; empty ones (null, undefined, '') are left out of the URL. */
export type QueryParams = Readonly<Record<string, string | number | boolean | null | undefined>>;

/** A file the API sent (an export, a print): its bytes and the name the server gave it. */
export interface DownloadedFile {
  readonly blob: Blob;
  readonly fileName: string;
}

/**
 * Typed calls to the backend. Each method returns the envelope's `data`; a failure arrives as an
 * `ApiError` (see `apiInterceptor`), never as a raw `HttpErrorResponse`.
 */
@Injectable({ providedIn: 'root' })
export class ApiClient {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  /** GET `path` (relative to the API base, e.g. `notifications/unread-count`). */
  get<T>(path: string, query?: QueryParams): Observable<T> {
    return this.unwrap(this.http.get<ApiResult<T>>(this.url(path), { params: toParams(query) }));
  }

  /** POST `body` to `path`; `withCredentials` sends cookies cross-origin too (the refresh cookie, D50 b). */
  post<T>(path: string, body: unknown = {}, options: { readonly withCredentials?: boolean } = {}): Observable<T> {
    return this.unwrap(this.http.post<ApiResult<T>>(this.url(path), body, options));
  }

  /** PUT `body` to `path`; `withCredentials` as in `post`. */
  put<T>(path: string, body: unknown = {}, options: { readonly withCredentials?: boolean } = {}): Observable<T> {
    return this.unwrap(this.http.put<ApiResult<T>>(this.url(path), body, options));
  }

  /** DELETE `path`. */
  delete<T>(path: string): Observable<T> {
    return this.unwrap(this.http.delete<ApiResult<T>>(this.url(path)));
  }

  /**
   * GET a file from `path` (`HandleFile` on the server). The name comes from `Content-Disposition`;
   * a failure still arrives as an `ApiError` (the interceptor reads the JSON out of the Blob).
   */
  download(path: string, query?: QueryParams): Observable<DownloadedFile> {
    return this.http
      .get(this.url(path), { params: toParams(query), responseType: 'blob', observe: 'response' })
      .pipe(map((response: HttpResponse<Blob>) => ({ blob: response.body ?? new Blob(), fileName: fileNameOf(response) })));
  }

  /**
   * POST `body` to `path` and get a file back: an import's errors file (the file is sent again,
   * D61), a print preview. Same answer and failures as `download`.
   */
  downloadPost(path: string, body: unknown): Observable<DownloadedFile> {
    return this.http
      .post(this.url(path), body, { responseType: 'blob', observe: 'response' })
      .pipe(map((response: HttpResponse<Blob>) => ({ blob: response.body ?? new Blob(), fileName: fileNameOf(response) })));
  }

  /** The absolute URL of `path`; also tells the interceptor which requests are API calls. */
  url(path: string): string {
    return `${this.baseUrl}/${path.replace(/^\/+/, '')}`;
  }

  private unwrap<T>(response: Observable<ApiResult<T>>): Observable<T> {
    return response.pipe(map((result) => result.data as T));
  }
}

function toParams(query: QueryParams | undefined): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(query ?? {})) {
    if (value !== null && value !== undefined && value !== '') {
      params = params.set(key, String(value));
    }
  }
  return params;
}

/** The file name from `Content-Disposition` (`filename*=UTF-8''…` first, then `filename="…"`). */
export function fileNameOf(response: HttpResponse<unknown>): string {
  const header = response.headers.get('Content-Disposition') ?? '';
  const encoded = /filename\*=UTF-8''([^;]+)/i.exec(header);
  if (encoded) {
    try {
      return decodeURIComponent(encoded[1].trim());
    } catch {
      // A broken encoding: fall back to the plain name.
    }
  }
  const plain = /filename="?([^";]+)"?/i.exec(header);
  return plain ? plain[1].trim() : 'download';
}

/** Hands a downloaded file to the browser's save (a temporary link with `download`). */
export function saveFile(file: DownloadedFile, document: Document): void {
  const url = URL.createObjectURL(file.blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = file.fileName;
  link.rel = 'noopener';
  document.body.appendChild(link);
  link.click();
  link.remove();
  // Give the browser a moment to start the download before the URL is freed.
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
