import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { catchError, filter, of, startWith, switchMap } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';

/** `GET /api/me/badges` (contract M1 §2.2). */
interface MyBadges {
  readonly approvals: number;
  readonly notifications: number;
  /** Sidebar group (its first URL segment) → its number; a group without one is absent. */
  readonly groups: Readonly<Record<string, number>>;
}

/**
 * Every number of the Topbar and the Sidebar, in one call (M1-S5): requests waiting for the user's
 * decision, unread notifications, and the Sidebar groups'. Read when the shell opens and after
 * every navigation; SignalR pushes replace the polling in M13-S5. A failed read keeps the last
 * numbers (the page itself shows real errors).
 */
@Injectable()
export class TopCounts {
  private readonly api = inject(ApiClient);

  readonly approvals = signal(0);
  readonly unread = signal(0);
  readonly groups = signal<MyBadges['groups']>({});

  constructor() {
    inject(Router)
      .events.pipe(
        filter((event) => event instanceof NavigationEnd),
        startWith(null),
        switchMap(() => this.api.get<MyBadges>('me/badges').pipe(catchError(() => of(null)))),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe((badges) => {
        if (badges) {
          this.approvals.set(badges.approvals);
          this.unread.set(badges.notifications);
          this.groups.set(badges.groups);
        }
      });
  }
}
