import { ChangeDetectionStrategy, Component, booleanAttribute, computed, inject, input, linkedSignal, output, signal } from '@angular/core';
import { LanguageService } from '../../core/i18n/language.service';
import { formatNumber } from '../pipes/format.pipes';
import { Button, CellDef, Kpi, Note, TabItem, Table, TableColumn, TableHead, Tabs } from '../ui';
import { DEFAULT_PAGE_SIZE } from '../ui/table/table.models';
import { ImportUpload } from './import-upload';
import { ImportCellError, ImportPreview, ImportRow } from './import.models';

type ReviewTab = 'errors' | 'all';

/** The row-number column's key (not a file column, so it can't clash with one). */
const ROW_KEY = '#';
/** The key of what each row will change, after the file's columns. */
const NOTE_KEY = '#note';

/**
 * Step 2 of an import (screen 74 «مراجعة»): how many rows are ready and how many have errors, the
 * rows with each error under its cell (in words, rule 3), and the three ways on: download the
 * errors, upload a fixed file, or add the valid rows now (the screen's one gold action).
 *
 * The screen owns the calls (the module's import endpoints); this shows the preview and says
 * what the user chose.
 *
 * ```html
 * <sr-import-review [preview]="preview()" [adding]="adding()" itemLabel="عميل"
 *                   (add)="addValid()" (downloadErrors)="errorsFile()" (uploadFixed)="read($event)" />
 * ```
 */
@Component({
  selector: 'sr-import-review',
  imports: [Button, CellDef, Kpi, Note, Table, TableHead, Tabs, ImportUpload],
  template: `
    <div class="summary">
      <sr-kpi tone="ok" i18n-label="@@import.valid" label="سليم وجاهز">{{ number(preview().validCount) }}</sr-kpi>
      <sr-kpi [tone]="preview().invalidCount ? 'bad' : ''" i18n-label="@@import.invalid" label="فيهم أخطاء">
        {{ number(preview().invalidCount) }}
      </sr-kpi>
      <sr-note [tone]="preview().invalidCount ? 'neu' : 'ok'">{{ advice() }}</sr-note>
    </div>

    <sr-table
      [caption]="preview().fileName"
      [columns]="columns()"
      [rows]="pageRows()"
      [rowKey]="rowKey"
      [rowTone]="rowTone"
      [total]="shown().length"
      [page]="page()"
      [pageSize]="pageSize()"
      (pageChange)="page.set($event)"
      (pageSizeChange)="setPageSize($event)"
      i18n-emptyHeading="@@import.noErrors"
      emptyHeading="مفيش أخطاء في الملف"
    >
      <div srTableHead class="tabs">
        <sr-tabs i18n-ariaLabel="@@import.tabs" ariaLabel="صفوف الملف" [tabs]="tabs()" [(selected)]="tab" />
      </div>
      <ng-template srCell="*" [srCellOf]="pageRows()" let-row let-key="key">
        @if (key === rowKeyName) {
          <span class="num">{{ number(row.row) }}</span>
        } @else if (key === noteKeyName) {
          {{ row.note }}
        } @else {
          @let value = row.values[key];
          @let error = errorOf(row, key);
          @if (value) {
            <bdi>{{ value }}</bdi>
          } @else if (error) {
            <span class="blank" i18n="@@import.blank">فاضي</span>
          } @else {
            <span class="blank">—</span>
          }
          @if (error) {
            <span class="cell-error">{{ error.message }}</span>
          }
        }
      </ng-template>
    </sr-table>

    @if (rowErrors().length) {
      <sr-note tone="bad">
        <ul class="row-errors">
          @for (line of rowErrors(); track $index) {
            <li>{{ line }}</li>
          }
        </ul>
      </sr-note>
    }

    <div class="actions">
      <span class="secondary">
        @if (preview().invalidCount && errorsFile()) {
          <button srButton type="button" (click)="downloadErrors.emit()" i18n="@@import.downloadErrors">حمّل ملف الأخطاء</button>
        }
        <sr-import-upload compact [busy]="reading()" (picked)="uploadFixed.emit($event)" />
      </span>
      <button srButton variant="primary" type="button" [loading]="adding()" [disabledReason]="addBlocked()" (click)="add.emit()">
        {{ addLabel() }}
      </button>
    </div>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 16px;
    }
    .summary {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
      gap: 12px;
      align-items: stretch;
    }
    .summary sr-note {
      grid-column: span 2;
      align-self: center;
    }
    @media (max-width: 640px) {
      .summary sr-note {
        grid-column: 1 / -1;
      }
    }
    .tabs {
      padding: 10px 20px 0;
      border-block-end: 1px solid var(--sr-line);
    }
    .num {
      color: var(--sr-text-muted);
      font-variant-numeric: tabular-nums;
    }
    .blank {
      color: var(--sr-text-faint);
    }
    .cell-error {
      display: block;
      margin-block-start: 2px;
      color: var(--sr-bad);
      font-size: 12px;
      line-height: 1.5;
    }
    .row-errors {
      margin: 0;
      padding-inline-start: 18px;
    }
    .actions {
      display: flex;
      align-items: center;
      justify-content: space-between;
      flex-wrap: wrap;
      gap: 10px;
    }
    .secondary {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImportReview {
  private readonly language = inject(LanguageService);

  readonly preview = input.required<ImportPreview>();
  /** «ضيف السليمين» is running. */
  readonly adding = input(false, { transform: booleanAttribute });
  /** A fixed file is being read. */
  readonly reading = input(false, { transform: booleanAttribute });

  /** False when the module has no errors file to download (an invoice's lines, contract M6 §2.6). */
  readonly errorsFile = input(true, { transform: booleanAttribute });

  /** «ضيف الـ ١١٤ السليمين». */
  readonly add = output<void>();
  /** «حمّل ملف الأخطاء». */
  readonly downloadErrors = output<void>();
  /** «ارفع ملف متصلّح»: an `.xlsx` within the limit. */
  readonly uploadFixed = output<File>();

  protected readonly rowKeyName = ROW_KEY;
  protected readonly noteKeyName = NOTE_KEY;
  protected readonly rowKey = (row: ImportRow) => row.row;
  protected readonly rowTone = (row: ImportRow) => (row.errors.length ? ('err' as const) : ('' as const));

  /** A new file starts on its errors, or on all rows when there are none. */
  protected readonly tab = linkedSignal<ReviewTab>(() => (this.preview().invalidCount ? 'errors' : 'all'));
  protected readonly pageSize = signal(DEFAULT_PAGE_SIZE);
  /** Back to page 1 on a new file, another tab or another page size. */
  protected readonly page = linkedSignal({
    source: () => [this.preview(), this.tab(), this.pageSize()] as const,
    computation: () => 1,
  });

  protected readonly tabs = computed<readonly TabItem<ReviewTab>[]>(() => [
    { id: 'errors', label: $localize`:@@import.tabErrors:فيها أخطاء`, count: this.number(this.preview().invalidCount) },
    { id: 'all', label: $localize`:@@import.tabAll:الكل`, count: this.number(this.preview().rows.length) },
  ]);

  protected readonly columns = computed<readonly TableColumn<ImportRow>[]>(() => [
    { key: ROW_KEY, header: $localize`:@@import.row:الصف`, width: '64px' },
    ...this.preview().columns.map((column) => ({
      key: column.key,
      header: column.required ? `${column.header} *` : column.header,
      cellClass: (row: ImportRow) => (this.errorOf(row, column.key) ? 'cell-err' : ''),
    })),
    ...(this.preview().rows.some((row) => row.note) ? [{ key: NOTE_KEY, header: $localize`:@@import.change:هيحصل إيه` }] : []),
  ]);

  protected readonly shown = computed(() =>
    this.tab() === 'errors' ? this.preview().rows.filter((row) => row.errors.length) : this.preview().rows,
  );

  protected readonly pageRows = computed(() => {
    const start = (this.page() - 1) * this.pageSize();
    return this.shown().slice(start, start + this.pageSize());
  });

  /** Errors that belong to the whole row (not a cell), on the rows shown: «صف ٤٨: …». */
  protected readonly rowErrors = computed(() =>
    this.pageRows().flatMap((row) =>
      row.errors.filter((error) => error.column === null).map((error) => {
        const number = this.number(row.row);
        return $localize`:@@import.rowError:صف ${number}:row:: ${error.message}:message:`;
      }),
    ),
  );

  protected readonly advice = computed(() => {
    const invalid = this.number(this.preview().invalidCount);
    return this.preview().invalidCount
      ? $localize`:@@import.advice:تقدر تضيف السليمين دلوقتي وتصلّح الـ ${invalid}:count: بعدين، أو تصلّح الملف كله وترفعه تاني.`
      : $localize`:@@import.allValid:كل الصفوف سليمة وجاهزة تتضاف.`;
  });

  protected readonly addLabel = computed(() => {
    const valid = this.number(this.preview().validCount);
    return $localize`:@@import.add:ضيف الـ ${valid}:count: السليمين`;
  });

  protected readonly addBlocked = computed(() =>
    this.preview().validCount ? '' : $localize`:@@import.nothingValid:مفيش صفوف سليمة تتضاف. صلّح الملف وارفعه تاني.`,
  );

  protected errorOf(row: ImportRow, key: string): ImportCellError | undefined {
    return row.errors.find((error) => error.column === key);
  }

  protected number(value: number): string {
    return formatNumber(this.language.intlLocale(), value, 0);
  }

  protected setPageSize(size: number): void {
    this.pageSize.set(size);
  }
}
