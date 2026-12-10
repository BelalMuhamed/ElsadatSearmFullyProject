import { DOCUMENT, Injectable, inject } from '@angular/core';

/** A marker only — never a token: «a session may exist», so a reload tries to restore it. */
const sessionKey = 'sr.session';

/** Where FE-S2 kept the refresh token itself (D50 a); removed on sight. */
const legacyRefreshKey = 'sr.refresh';

/**
 * Where the session lives (D50 b, M1-S3):
 * - the access token only in memory, so a script that reads storage never finds it;
 * - the refresh token in the API's HttpOnly cookie `sr_rt`, which this page can't read at all;
 * - here only a marker of whether a session may exist: in `localStorage` when «افتكرني» is ticked
 *   (survives closing the browser), otherwise in `sessionStorage` (gone when the tab closes).
 */
@Injectable({ providedIn: 'root' })
export class TokenStore {
  private readonly window = inject(DOCUMENT).defaultView;
  private access: string | null = null;
  /** Also kept here, so blocked storage still gives a session for this page. */
  private active = false;

  constructor() {
    for (const store of [this.local(), this.session()]) {
      try {
        store?.removeItem(legacyRefreshKey);
      } catch {
        // Blocked storage has nothing to remove.
      }
    }
  }

  /** The current access token, or null before sign-in / after a reload until the refresh. */
  get accessToken(): string | null {
    return this.access;
  }

  /** True when a refresh cookie may exist, so asking the API for a new access token makes sense. */
  get hasSession(): boolean {
    return this.active || read(this.local()) !== null || read(this.session()) !== null;
  }

  /** True when «افتكرني» was ticked: the session outlives the browser. */
  get remembered(): boolean {
    return read(this.local()) !== null;
  }

  /** Keeps the access token after sign-in; `remember` picks where the marker goes. */
  save(accessToken: string, remember: boolean): void {
    this.access = accessToken;
    this.active = true;
    this.clearStorage();
    write(remember ? this.local() : this.session());
  }

  /** Keeps the access token a refresh returned; the marker stays where it was. */
  replace(accessToken: string): void {
    this.access = accessToken;
    this.active = true;
  }

  /** Forgets the session (sign-out, or the session ended on the server). */
  clear(): void {
    this.access = null;
    this.active = false;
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
    return store?.getItem(sessionKey) ?? null;
  } catch {
    return null;
  }
}

function write(store: Storage | null): void {
  try {
    store?.setItem(sessionKey, '1');
  } catch {
    // Full or blocked: the session lasts for this page only.
  }
}

function remove(store: Storage | null): void {
  try {
    store?.removeItem(sessionKey);
  } catch {
    // Blocked storage has nothing to remove.
  }
}
