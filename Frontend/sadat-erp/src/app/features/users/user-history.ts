import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { ApiError, PagedResult } from '../../core/api/api.models';
import { LanguageService } from '../../core/i18n/language.service';
import { PermissionCatalog, permissionNames } from '../../core/permissions/permission-catalog';
import { SrDatePipe } from '../../shared/pipes/format.pipes';
import { Skeleton, State } from '../../shared/ui';
import { Pager } from '../../shared/ui/table/pager';
import { PermissionHistoryChange, PermissionHistoryItem } from './user-permissions.models';

/** A line of a change: what happened, and to which permissions. */
interface HistoryLine {
  readonly label: string;
  readonly text: string;
}

const lineLabels = {
  granted: $localize`:@@userHistory.granted:اتضافتله:`,
  grantUndone: $localize`:@@userHistory.grantUndone:اتلغى استثناء الزيادة:`,
  revoked: $localize`:@@userHistory.revoked:اتشالت منه:`,
  revokeUndone: $localize`:@@userHistory.revokeUndone:اتلغى استثناء الشيل:`,
  category: $localize`:@@userHistory.category:الفئة:`,
};

/** Screen 11's «السجل» tab: every change to this user's permissions and category, newest first. */
@Component({
  selector: 'sr-user-history',
  imports: [Pager, Skeleton, SrDatePipe, State],
  template: `
    @if (error(); as failure) {
      <sr-state kind="error" i18n-heading="@@userHistory.loadFailed" heading="مقدرناش نجيب السجل" [error]="failure" (retry)="retry.emit()" />
    } @else if (page(); as loaded) {
      @if (loaded.totalCount === 0) {
        <sr-state kind="empty" i18n-heading="@@userHistory.empty" heading="صلاحياته متغيرتش لسه" />
      } @else {
        <ol>
          @for (entry of entries(); track entry.item.id) {
            <li>
              <div class="top">
                <b>{{ entry.item.text }}</b>
                <span class="muted">
                  @if (entry.item.by) {
                    <bdi>{{ entry.item.by }}</bdi> ·
                  }
                  {{ entry.item.at | srDate: 'dateTime' }}
                </span>
              </div>
              @for (line of entry.lines; track $index) {
                <p>
                  <span class="dim">{{ line.label }}</span> {{ line.text }}
                </p>
              }
              @if (entry.item.note) {
                <p class="dim">{{ entry.item.note }}</p>
              }
            </li>
          }
        </ol>
        @if (loaded.totalPages > 1) {
          <div class="sr-tfoot">
            <sr-pager [page]="loaded.page" [pageSize]="pageSize()" [pageSizes]="[pageSize()]" [total]="loaded.totalCount" (pageChange)="pageChange.emit($event)" />
          </div>
        }
      }
    } @else {
      <div class="wait"><sr-skeleton [lines]="4" /></div>
    }
  `,
  styles: `
    ol {
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      display: flex;
      flex-direction: column;
      gap: 4px;
      padding: 14px 20px;
      font-size: 13px;
    }
    li + li {
      border-block-start: 1px solid var(--sr-line);
    }
    .top {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: 4px 12px;
    }
    .top .muted {
      font-size: 12px;
    }
    p {
      margin: 0;
      line-height: 1.8;
    }
    .wait {
      padding: 20px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UserHistory {
  private readonly comma = inject(LanguageService).language === 'ar' ? '، ' : ', ';

  /** The page read; null while it is on its way. */
  readonly page = input.required<PagedResult<PermissionHistoryItem> | null>();
  readonly error = input.required<ApiError | null>();
  /** For the permissions' names. */
  readonly catalog = input.required<PermissionCatalog | null>();
  readonly pageSize = input.required<number>();

  readonly pageChange = output<number>();
  readonly retry = output<void>();

  private readonly names = computed(() => {
    const catalog = this.catalog();
    return catalog ? permissionNames(catalog) : new Map<string, string>();
  });

  protected readonly entries = computed(() =>
    (this.page()?.items ?? []).map((item) => ({ item, lines: item.changes.flatMap((change) => this.lines(change)) })),
  );

  private lines(change: PermissionHistoryChange): HistoryLine[] {
    switch (change.field) {
      case 'Category':
        return [
          {
            label: lineLabels.category,
            text: change.old
              ? $localize`:@@userHistory.fromTo:من «${change.old}:old:» لـ «${change.new ?? '—'}:new:»`
              : `«${change.new ?? '—'}»`,
          },
        ];
      case 'Granted':
        return this.difference(change, lineLabels.granted, lineLabels.grantUndone);
      case 'Revoked':
        return this.difference(change, lineLabels.revoked, lineLabels.revokeUndone);
      default:
        return [{ label: `${change.field}:`, text: change.new ?? '—' }];
    }
  }

  /** The codes that joined the list, and those that left it. */
  private difference(change: PermissionHistoryChange, joined: string, left: string): HistoryLine[] {
    const old = codes(change.old);
    const now = codes(change.new);
    return [
      { label: joined, codes: now.filter((code) => !old.includes(code)) },
      { label: left, codes: old.filter((code) => !now.includes(code)) },
    ]
      .filter((line) => line.codes.length > 0)
      .map((line) => ({ label: line.label, text: line.codes.map((code) => this.names().get(code) ?? code).join(this.comma) }));
  }
}

function codes(list: string | null): string[] {
  return list ? list.split(',').map((code) => code.trim()) : [];
}
