import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ApiClient, QueryParams, saveFile } from '../../core/api/api-client';
import { ApiError } from '../../core/api/api.models';
import { LanguageService } from '../../core/i18n/language.service';
import { formatNumber } from '../pipes/format.pipes';
import { Button, DialogBody, DialogFooter, DialogHeader, Note, Seg, SegOption, ToastService } from '../ui';
import { RowKey, TableColumn } from '../ui/table/table.models';

/** The file type (D59): what `ExportFormat` takes on the server. */
export type ExportFormat = 'excel' | 'pdf';

/** Which rows go into the file (D59). */
export type ExportScope = 'page' | 'all' | 'selected';

/** The most rows a direct export returns (D45, `ExportLimits.MaxRows` on the server) until F14. */
export const EXPORT_MAX_ROWS = 5000;

/**
 * One more choice a list's export takes, shown as a switch under «الشكل» (the journal's «قيد في
 * كل سطر / سطر قيد في كل سطر»); sent as `key=value`.
 */
export interface ExportChoice {
  readonly key: string;
  readonly label: string;
  readonly options: readonly SegOption<string>[];
  /** The starting option. */
  readonly value: string;
}

/** What a list screen hands the export dialog: a snapshot of the table as the user sees it. */
export interface ExportRequest {
  /** The list's title («فواتير البيع»); the dialog says «تصدير فواتير البيع». */
  readonly title: string;
  /** The module's export endpoint, e.g. `sales/invoices/export`. */
  readonly path: string;
  /** The start of the file name the server gives (`sales-invoices` → `sales-invoices-20261019-1412.xlsx`). */
  readonly fileNamePrefix: string;
  /** The table's columns; the ones with `exportable: false` are left out. */
  readonly columns: readonly TableColumn<never>[];
  /** The filters in effect (`ListQuery.filters()`). */
  readonly filters: Readonly<Record<string, string>>;
  readonly page: number;
  readonly pageSize: number;
  /** Rows on the current page. */
  readonly pageCount: number;
  /** All rows with these filters. */
  readonly total: number;
  /** Picked rows (kept across pages). */
  readonly selection: readonly RowKey[];
  /** The file is always the whole list (a tree without pages, screen 39): no «what to export» choice. */
  readonly whole?: boolean;
  /** The server decides the columns (the stock matrix: one per warehouse), so there is no column choice. */
  readonly fixedColumns?: boolean;
  readonly choice?: ExportChoice;
}

/**
 * «تصدير …» (screen 65, D59): Excel or PDF; the current page, all results with these filters, or
 * the picked rows; which columns. The server builds the file (logo, filters, who and when, F10).
 * Above 5000 rows the button stays off and says why (D45, rule 5) until background exports (F14).
 *
 * Open it with `ExportButton`, or `ModalService.open(ExportDialog, { data: request })`.
 */
@Component({
  selector: 'sr-export-dialog',
  imports: [Button, DialogHeader, DialogBody, DialogFooter, Note, Seg],
  template: `
    <sr-dialog-header [heading]="heading" />
    <sr-dialog-body>
      <div class="group">
        <span class="label" aria-hidden="true" i18n="@@export.format">الشكل</span>
        <sr-seg i18n-ariaLabel="@@export.format" ariaLabel="الشكل" [options]="formats" [(value)]="format" />
      </div>

      @if (data.choice; as choice) {
        <div class="group">
          <span class="label" aria-hidden="true">{{ choice.label }}</span>
          <sr-seg [ariaLabel]="choice.label" [options]="choice.options" [(value)]="choiceValue" />
        </div>
      }

      @if (!data.whole) {
        <fieldset class="group">
          <legend class="label" i18n="@@export.scope">إيه اللي يتصدّر</legend>
          <label class="choice">
            <input type="radio" name="export-scope" value="page" [checked]="scope() === 'page'" (change)="scope.set('page')" />
            <span i18n="@@export.scopePage">الصفحة الحالية</span>
            <span class="count">({{ number(data.pageCount) }})</span>
          </label>
          <label class="choice">
            <input type="radio" name="export-scope" value="all" [checked]="scope() === 'all'" (change)="scope.set('all')" />
            <span i18n="@@export.scopeAll">كل النتايج بالفلاتر دي</span>
            <span class="count">({{ number(data.total) }})</span>
          </label>
          <label class="choice" [class.off]="!data.selection.length">
            <input
              type="radio"
              name="export-scope"
              value="selected"
              [disabled]="!data.selection.length"
              [checked]="scope() === 'selected'"
              (change)="scope.set('selected')"
            />
            <span i18n="@@export.scopeSelected">المحددين بس</span>
            <span class="count">
              @if (data.selection.length) {
                ({{ number(data.selection.length) }})
              } @else {
                (<ng-container i18n="@@export.noneSelected">محددتش حاجة</ng-container>)
              }
            </span>
          </label>
        </fieldset>
      }

      @if (!data.fixedColumns) {
        <fieldset class="group">
          <legend class="label"><ng-container i18n="@@export.columns">الأعمدة</ng-container></legend>
          <div class="columns">
            @for (column of columns; track column.key) {
              <label class="choice">
                <input type="checkbox" class="sr-check" [checked]="picked().has(column.key)" (change)="toggleColumn(column.key)" />
                <span>{{ column.header }}</span>
              </label>
            }
          </div>
        </fieldset>
      }

      <div class="file">
        <span><ng-container i18n="@@export.fileName">اسم الملف:</ng-container> <bdi class="mono">{{ fileName() }}</bdi></span>
        <span class="dim" i18n="@@export.fileHas">فيه اللوجو، والفلاتر المستخدمة، ومين صدّره وإمتى.</span>
      </div>

      @if (failure(); as error) {
        <sr-note tone="bad" role="alert">{{ error.message }}</sr-note>
      }
    </sr-dialog-body>
    <sr-dialog-footer>
      <button srButton variant="primary" type="button" [loading]="busy()" [disabledReason]="blocked()" (click)="export()">
        {{ action() }}
      </button>
      <button srButton type="button" (click)="ref.close()" i18n="@@export.cancel">إلغاء</button>
    </sr-dialog-footer>
  `,
  styles: `
    .group {
      display: flex;
      flex-direction: column;
      gap: 8px;
      margin: 0;
      padding: 0;
      border: 0;
    }
    .label {
      padding: 0;
      color: var(--sr-text-soft);
      font-size: 12.5px;
      font-weight: 600;
    }
    .choice {
      display: flex;
      align-items: center;
      gap: 8px;
      color: var(--sr-text);
      cursor: pointer;
    }
    .choice.off {
      color: var(--sr-text-faint);
      cursor: not-allowed;
    }
    .choice input[type='radio'] {
      inline-size: 16px;
      block-size: 16px;
      margin: 0;
      accent-color: var(--sr-switch-on);
    }
    .count {
      color: var(--sr-text-muted);
      font-variant-numeric: tabular-nums;
    }
    .columns {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(150px, 1fr));
      gap: 8px 16px;
    }
    .file {
      display: flex;
      flex-direction: column;
      gap: 4px;
      padding: 12px 14px;
      border-radius: var(--sr-radius-control);
      background: var(--sr-control-bg);
      font-size: 13px;
    }
    .dim {
      color: var(--sr-text-muted);
      font-size: 12.5px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExportDialog {
  protected readonly data = inject<ExportRequest>(DIALOG_DATA);
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);
  private readonly api = inject(ApiClient);
  private readonly language = inject(LanguageService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);

  protected readonly heading = $localize`:@@export.title:تصدير ${this.data.title}:title:`;
  protected readonly formats: readonly SegOption<ExportFormat>[] = [
    { value: 'excel', label: 'Excel' },
    { value: 'pdf', label: 'PDF' },
  ];
  protected readonly columns = this.data.columns.filter((column) => column.exportable !== false);

  protected readonly format = signal<ExportFormat>('excel');
  protected readonly choiceValue = signal<string | null>(this.data.choice?.value ?? null);
  protected readonly scope = signal<ExportScope>(this.data.selection.length ? 'selected' : 'all');
  protected readonly picked = signal(new Set(this.columns.map((column) => column.key)));
  protected readonly busy = signal(false);
  protected readonly failure = signal<ApiError | null>(null);

  protected readonly rows = computed(() => {
    switch (this.scope()) {
      case 'page':
        return this.data.pageCount;
      case 'selected':
        return this.data.selection.length;
      default:
        return this.data.total;
    }
  });

  /** Why the export can't run now (rule 5); '' when it can. */
  protected readonly blocked = computed(() => {
    if (this.rows() > EXPORT_MAX_ROWS) {
      const max = this.number(EXPORT_MAX_ROWS);
      return $localize`:@@export.tooMany:أكتر من ${max}:max: صف. ضيّق الفلاتر وجرّب تاني.`;
    }
    if (this.rows() === 0) {
      return $localize`:@@export.nothing:مفيش صفوف تتصدّر.`;
    }
    if (!this.data.fixedColumns && this.picked().size === 0) {
      return $localize`:@@export.noColumns:اختار عمود واحد على الأقل.`;
    }
    return '';
  });

  protected readonly action = computed(() => {
    const count = this.number(this.rows());
    return this.format() === 'pdf'
      ? $localize`:@@export.actionPdf:صدّر PDF (${count}:count:)`
      : $localize`:@@export.actionExcel:صدّر Excel (${count}:count:)`;
  });

  /** The name the server will give (`ExportService`: prefix-yyyyMMdd-HHmm), from the time the dialog opened. */
  protected readonly fileName = computed(
    () => `${this.data.fileNamePrefix}-${this.stamp}.${this.format() === 'pdf' ? 'pdf' : 'xlsx'}`,
  );
  private readonly stamp = cairoStamp(new Date());

  protected number(value: number): string {
    return formatNumber(this.language.intlLocale(), value, 0);
  }

  protected toggleColumn(key: string): void {
    this.picked.update((keys) => {
      const next = new Set(keys);
      if (!next.delete(key)) {
        next.add(key);
      }
      return next;
    });
  }

  /** The query the module's export endpoint reads (D59). */
  protected query(): QueryParams {
    const scope = this.scope();
    return {
      ...this.data.filters,
      ...(this.data.choice ? { [this.data.choice.key]: this.choiceValue() } : {}),
      format: this.format(),
      // In the table's order, not the order they were ticked.
      columns: this.data.fixedColumns
        ? null
        : this.columns.filter((column) => this.picked().has(column.key)).map((column) => column.key).join(','),
      ids: scope === 'selected' ? this.data.selection.join(',') : null,
      page: scope === 'page' ? this.data.page : null,
      pageSize: scope === 'page' ? this.data.pageSize : null,
    };
  }

  protected export(): void {
    if (this.busy() || this.blocked()) {
      return;
    }
    this.busy.set(true);
    this.failure.set(null);
    this.api.download(this.data.path, this.query()).subscribe({
      next: (file) => {
        saveFile(file, this.document);
        this.toast.success($localize`:@@export.done:الملف نزل: ${file.fileName}:fileName:`);
        this.ref.close(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.failure.set(error instanceof ApiError ? error : null);
      },
    });
  }
}

/** `20261019-1412` in the company's time zone, like the server's file names. */
export function cairoStamp(date: Date): string {
  const parts = new Intl.DateTimeFormat('en-GB', {
    timeZone: 'Africa/Cairo',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  }).formatToParts(date);
  const part = (type: Intl.DateTimeFormatPartTypes) => parts.find((p) => p.type === type)?.value ?? '';
  return `${part('year')}${part('month')}${part('day')}-${part('hour')}${part('minute')}`;
}
