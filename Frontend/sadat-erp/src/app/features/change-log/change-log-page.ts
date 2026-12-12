import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, of } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AdminPermissions } from '../../core/permissions/permission-codes';
import { ExportButton } from '../../shared/export';
import { createListQuery } from '../../shared/list/list-query';
import { formatDate, formatNumber, formatWhen } from '../../shared/pipes/format.pipes';
import { Button, CellDef, Crumb, FilterBar, FilterDates, FilterOption, FilterSelect, PageHeader, Search, Table, TableColumn, TableNote, today } from '../../shared/ui';
import { ChangeLogField, ChangeLogItem } from './change-log.models';
import { ChangeLogService } from './change-log.service';
import { ChangeLogTarget, changeLogTarget } from './change-log-links';

/** Changes a line shows before «و N كمان» (D106). */
const SHOWN_CHANGES = 2;

/** A line as the table shows it. */
interface ChangeLogRow {
  readonly id: number;
  readonly when: string;
  /** The full moment, for the tooltip. */
  readonly moment: string;
  readonly userName: string;
  readonly isSystem: boolean;
  readonly areaName: string;
  readonly title: string;
  readonly changes: readonly ChangeLogField[];
  readonly note: string | null;
  readonly target: ChangeLogTarget | null;
}

/** The filters the list keeps in its URL (D58). */
const filterKeys = ['userId', 'area', 'from', 'to', 'search'] as const;

/**
 * Screen 78 — the change log (M2-S4): who changed what and when, newest first, read only (D30).
 * Whoever has its View permission sees all of it (D99). Filters: the person (or «السيستم»), the
 * screen, from/to (D105) and the document number or name. A line with several fields shows the
 * first two and «و N كمان» (D106); «افتح» goes to the thing when its page exists and the user may
 * see it (`change-log-links.ts`).
 */
@Component({
  selector: 'sr-change-log-page',
  imports: [Button, CellDef, ExportButton, FilterBar, FilterDates, FilterSelect, PageHeader, RouterLink, Search, Table, TableNote],
  templateUrl: './change-log-page.html',
  styleUrl: './change-log-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChangeLogPage {
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);

  protected readonly list = createListQuery<ChangeLogItem>({ path: 'change-log', filters: filterKeys });

  protected readonly title = $localize`:@@nav.admin.changeLog:سجل التغييرات`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.admin:الإدارة` }, { label: this.title }];
  protected readonly canExport = computed(() => this.auth.can(AdminPermissions.changeLogExport));
  protected readonly today = today();
  /** From before to after: points left in Arabic, right in English. */
  protected readonly arrow = $localize`:@@changeLog.arrow:←`;

  // Without the choices the two lists aren't shown; the log works the same.
  private readonly choices = toSignal(inject(ChangeLogService).filters().pipe(catchError(() => of(null))), { initialValue: null });
  protected readonly userOptions = computed<readonly FilterOption[]>(() => (this.choices()?.users ?? []).map((user) => ({ value: user.id, label: user.name })));
  protected readonly areaOptions = computed<readonly FilterOption[]>(() => (this.choices()?.areas ?? []).map((area) => ({ value: area.code, label: area.name })));

  protected readonly columns: readonly TableColumn<ChangeLogRow>[] = [
    { key: 'occurredAt', header: $localize`:@@changeLog.when:إمتى`, width: '150px' },
    { key: 'user', header: $localize`:@@changeLog.who:مين`, width: '150px' },
    { key: 'area', header: $localize`:@@changeLog.area:الشاشة`, width: '150px' },
    { key: 'title', header: $localize`:@@changeLog.what:إيه اللي اتغير` },
    { key: 'changes', header: $localize`:@@changeLog.beforeAfter:قبل ← بعد` },
    { key: 'open', header: $localize`:@@changeLog.open:افتح`, hideHeader: true, exportable: false, width: '90px' },
  ];
  /** The export has the user's note as its own column. */
  protected readonly exportColumns: readonly TableColumn<never>[] = [
    ...this.columns.filter((column) => column.exportable !== false),
    { key: 'note', header: $localize`:@@changeLog.note:ملاحظة` },
  ];

  /** Lines whose changes are all shown (D106). */
  private readonly expanded = signal<ReadonlySet<number>>(new Set());

  protected readonly rows = computed<readonly ChangeLogRow[]>(() => {
    const locale = this.language.intlLocale();
    const can = (code: string) => this.auth.can(code);
    return this.list.items().map((item) => ({
      id: item.id,
      when: formatWhen(locale, item.occurredAt),
      moment: formatDate(locale, item.occurredAt, 'dateTime'),
      userName: item.userName,
      isSystem: item.userId === null,
      areaName: item.areaName,
      title: item.title,
      changes: item.changes,
      note: item.note,
      target: changeLogTarget(item.link, can),
    }));
  });
  protected readonly rowKey = (row: ChangeLogRow) => row.id;

  protected shownChanges(row: ChangeLogRow): readonly ChangeLogField[] {
    return this.expanded().has(row.id) ? row.changes : row.changes.slice(0, SHOWN_CHANGES);
  }

  protected hiddenCount(row: ChangeLogRow): number {
    return this.expanded().has(row.id) ? 0 : Math.max(0, row.changes.length - SHOWN_CHANGES);
  }

  protected moreText(count: number): string {
    const shown = formatNumber(this.language.intlLocale(), count);
    return $localize`:@@changeLog.more:و${shown}:count: كمان`;
  }

  protected expand(row: ChangeLogRow): void {
    this.expanded.update((ids) => new Set(ids).add(row.id));
  }

  protected setDates(key: 'from' | 'to', day: string | null): void {
    void this.list.setFilter(key, day);
  }
}
