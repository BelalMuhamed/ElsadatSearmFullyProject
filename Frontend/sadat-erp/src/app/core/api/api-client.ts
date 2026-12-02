import { HttpClient, HttpParams } from '@angular/common/http';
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

  /** POST `body` to `path`. */
  post<T>(path: string, body: unknown = {}): Observable<T> {
    return this.unwrap(this.http.post<ApiResult<T>>(this.url(path), body));
  }

  /** PUT `body` to `path`. */
  put<T>(path: string, body: unknown = {}): Observable<T> {
    return this.unwrap(this.http.put<ApiResult<T>>(this.url(path), body));
  }

  /** DELETE `path`. */
  delete<T>(path: string): Observable<T> {
    return this.unwrap(this.http.delete<ApiResult<T>>(this.url(path)));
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
