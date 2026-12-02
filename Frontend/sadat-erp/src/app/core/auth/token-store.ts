import { DOCUMENT, Injectable, inject } from '@angular/core';

const refreshKey = 'sr.refresh';

/**
 * Where the tokens live (D50 a, until M1):
 * - the access token only in memory, so a script that reads storage never finds it;
 * - the refresh token in `localStorage` when «افتكرني» is ticked (survives closing the browser),
 *   otherwise in `sessionStorage` (gone when the tab closes).
 *
 * In M1 (D50 b) the refresh token moves to an HttpOnly cookie set by the API, and this class keeps
 * only the access token.
 */
@Injectable({ providedIn: 'root' })
export class TokenStore {
  private readonly window = inject(DOCUMENT).defaultView;
  private access: string | null = null;
  /** Also kept here, so blocked storage still gives a session for this page. */
  private refresh: string | null = null;

  /** The current access token, or null before sign-in / after a reload until the refresh. */
  get accessToken(): string | null {
    return this.access;
  }

  /**
   * The refresh token. Storage first: another tab of a remembered session may have rotated it;
   * memory only when storage is blocked.
   */
  get refreshToken(): string | null {
    return read(this.local()) ?? read(this.session()) ?? this.refresh;
  }

  /** Keeps a new pair after sign-in; `remember` picks the storage. */
  save(accessToken: string, refreshToken: string, remember: boolean): void {
    this.access = accessToken;
    this.refresh = refreshToken;
    this.clearStorage();
    write(remember ? this.local() : this.session(), refreshToken);
  }

  /** Keeps the pair a refresh returned (the refresh token rotates), in the storage it was in. */
  replace(accessToken: string, refreshToken: string): void {
    this.save(accessToken, refreshToken, read(this.local()) !== null);
  }

  /** Forgets both tokens (sign-out, or the session ended on the server). */
  clear(): void {
    this.access = null;
    this.refresh = null;
    this.clearStorage();
  }

  private clearStorage(): void {
    remove(this.local());
    remove(this.session());
  }

  private local(): Storage | null {
    return storage(() => this.window?.localStorage);
  }

  private session(): Storage | null {
    return storage(() => this.window?.sessionStorage);
  }
}

/** Storage can be blocked (privacy settings): then the session lasts for this page only. */
function storage(get: () => Storage | undefined): Storage | null {
  try {
    return get() ?? null;
  } catch {
    return null;
  }
}

function read(store: Storage | null): string | null {
  try {
    return store?.getItem(refreshKey) ?? null;
  } catch {
    return null;
  }
}

function write(store: Storage | null, value: string): void {
  try {
    store?.setItem(refreshKey, value);
  } catch {
    // Full or blocked: the session lasts for this page only.
  }
}

function remove(store: Storage | null): void {
  try {
    store?.removeItem(refreshKey);
  } catch {
    // Blocked storage has nothing to remove.
  }
}
