import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { catchError, filter, forkJoin, map, of, startWith, switchMap } from 'rxjs';
import { ApiClient } from '../../core/api/api-client';

/** `GET /api/approvals/summary` (only the part the Topbar shows). */
interface ApprovalSummary {
  readonly total: number;
}

/** `GET /api/notifications/unread-count`. */
interface UnreadCount {
  readonly count: number;
}

/**
 * The Topbar's two numbers: requests waiting for the user's decision and unread notifications.
 * Read when the shell opens and after every navigation; SignalR pushes replace the polling in
 * M13-S5. A failed read keeps the last numbers (the page itself shows real errors).
 */
@Injectable()
export class TopCounts {
  private readonly api = inject(ApiClient);

  readonly approvals = signal(0);
  readonly unread = signal(0);

  constructor() {
    inject(Router)
      .events.pipe(
        filter((event) => event instanceof NavigationEnd),
        startWith(null),
        switchMap(() =>
          forkJoin({
            approvals: this.api.get<ApprovalSummary>('approvals/summary').pipe(
              map((summary) => summary.total),
              catchError(() => of(this.approvals())),
            ),
            unread: this.api.get<UnreadCount>('notifications/unread-count').pipe(
              map((unread) => unread.count),
              catchError(() => of(this.unread())),
            ),
          }),
        ),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe(({ approvals, unread }) => {
        this.approvals.set(approvals);
        this.unread.set(unread);
      });
  }
}
