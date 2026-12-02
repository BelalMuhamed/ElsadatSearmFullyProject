/**
 * The backend's response envelope (`Domain.Common.Result<T>`, D22), as it arrives in JSON.
 * Every endpoint returns it; `ApiClient` unwraps `data` on success and `apiInterceptor` turns a
 * failure into an `ApiError`.
 */
export interface ApiResult<T> {
  readonly isSuccess: boolean;
  /** Localized text in the request's `Accept-Language`. */
  readonly message: string | null;
  /** Stable error code (the message key, e.g. `Auth.InvalidCredentials`); null on success. */
  readonly code: string | null;
  readonly statusCode: number;
  readonly data: T | null;
  /** Field errors, keyed by field name (validation failures only). */
  readonly errors: Readonly<Record<string, readonly string[]>> | null;
  /** Finds the failure in the server logs; null on success. */
  readonly traceId: string | null;
}

/** The only shape of a paged list (D23), returned as the `data` of an `ApiResult`. */
export interface PagedResult<T> {
  readonly items: readonly T[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
  readonly totalPages: number;
}

/** Codes the client produces itself, when there is no server answer to read one from. */
export const ClientErrorCodes = {
  /** The request never reached the server (no network, server down) — screen 14's offline state. */
  offline: 'Client.Offline',
  /** Not an HTTP failure at all (a bug in the client); status is -1. */
  unexpected: 'Client.Unexpected',
} as const;

/**
 * A failed API call, in one shape whatever went wrong. Screens show `message` (already in the
 * user's language) and `traceId` (so support can find it), and put `fieldErrors` under the fields.
 */
export class ApiError {
  constructor(
    /** HTTP status; 0 when the server could not be reached. */
    readonly status: number,
    readonly code: string,
    readonly message: string,
    readonly traceId: string | null = null,
    readonly fieldErrors: Readonly<Record<string, readonly string[]>> = {},
  ) {}

  /** True when the server could not be reached at all. */
  get offline(): boolean {
    return this.status === 0;
  }
}
