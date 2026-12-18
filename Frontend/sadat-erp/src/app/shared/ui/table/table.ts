import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  TemplateRef,
  booleanAttribute,
  computed,
  contentChildren,
  inject,
  input,
  model,
  numberAttribute,
  output,
} from '@angular/core';
import { ApiError } from '../../../core/api/api.models';
import { LanguageService } from '../../../core/i18n/language.service';
import { formatDate, formatMoney, formatNumber } from '../../pipes/format.pipes';
import { State } from '../state/state';
import { CellContext, CellDef, TableNote } from './cell';
import { Pager } from './pager';
import { ColumnKind, DEFAULT_PAGE_SIZE, PAGE_SIZES, RowKey, RowTone, TableColumn } from './table.models';

/** Rows of grey bars while the first page loads. */
const SKELETON_ROWS = 5;

/**
 * The list table every screen uses (rule 8, D57): a card with a header that stays in view while
 * the rows scroll, a horizontal scroll on narrow screens, and under it a note and the pager
 * «١–٢٥ من ١٤٢». The screen gives the columns; it draws only the special cells (`srCell`).
 *
 * States: the first load shows grey rows; a reload keeps the rows dimmed; an error shows
 * `sr-state` with «حاول تاني» (`retry`); no rows shows the empty state in the screen's words.
 * The filter row sits above the table, outside it (`sr-filter-bar`).
 *
 * Paging is shown when `total` is set (a server list). Without it the table shows all `rows`
 * (invoice lines). A screen that pages its own rows passes them sliced, with `total`.
 *
 * `srCell="*"` draws every column that has no template of its own (columns known only at run
 * time, like an import file's). `[srTableHead]` content goes above the rows (tabs).
 *
 * ```html
 * <sr-table i18n-caption caption="فواتير البيع" [columns]="columns" [rows]="list.items()"
 *           [loading]="list.loading()" [error]="list.error()" (retry)="list.reload()"
 *           [page]="list.page()" [pageSize]="list.pageSize()" [total]="list.total()"
 *           (pageChange)="list.setPage($event)" (pageSizeChange)="list.setPageSize($event)"
 *           selectable [(selection)]="picked">
 *   <ng-template srCell="status" [srCellOf]="list.items()" let-row>…</ng-template>
 *   <span srTableNote>الصافي بالجنيه</span>
 * </sr-table>
 * ```
 */
@Component({
  selector: 'sr-table',
  imports: [NgTemplateOutlet, Pager, State],
  template: `
    <ng-content select="[srTableHead]" />
    <div
      class="sr-tbl-wrap"
      role="region"
      tabindex="0"
      [attr.aria-label]="caption()"
      [attr.aria-busy]="loading()"
      [style.--sr-tbl-max-h]="maxHeight() || null"
    >
      <table class="sr-tbl" [class.busy]="loading() && rows().length > 0" [style.min-inline-size]="minWidth()">
        <caption class="sr-only">{{ caption() }}</caption>
        <thead>
          <tr>
            @if (selectable()) {
              <th class="pick" scope="col">
                <input
                  type="checkbox"
                  class="sr-check"
                  [checked]="allPicked()"
                  [indeterminate]="somePicked()"
                  [disabled]="!pageKeys().length"
                  (change)="toggleAll()"
                  i18n-aria-label="@@table.selectPage"
                  aria-label="حدد كل الصفوف في الصفحة دي"
                />
              </th>
            }
            @for (column of columns(); track column.key) {
              <th scope="col" [class.num]="numeric(column)" [class.pin]="column.pinned" [style.inline-size]="column.width">
                @if (column.hideHeader) {
                  <span class="sr-only">{{ column.header }}</span>
                } @else {
                  {{ column.header }}
                }
              </th>
            }
          </tr>
        </thead>

        <tbody>
          @if (error(); as failure) {
            <tr class="state">
              <td [attr.colspan]="span()">
                <sr-state kind="error" [heading]="errorHeading()" [error]="failure" (retry)="retry.emit()" />
              </td>
            </tr>
          } @else if (loading() && !rows().length) {
            <tr class="sr-only">
              <td [attr.colspan]="span()" role="status" i18n="@@state.loading">بيحمّل…</td>
            </tr>
            @for (_ of skeletonRows; track $index) {
              <tr class="skel" aria-hidden="true">
                @for (_ of placeholders(); track $index) {
                  <td><span class="sr-tbl-bar"></span></td>
                }
              </tr>
            }
          } @else if (!rows().length) {
            <tr class="state">
              <td [attr.colspan]="span()">
                <sr-state kind="empty" [heading]="emptyHeading()" [message]="emptyMessage()" />
              </td>
            </tr>
          } @else {
            @for (row of rows(); track keyOf(row, $index); let index = $index) {
              <tr [class]="rowTone()(row)" [class.sel]="rowTone()(row) === 'sel' || isPicked(row, index)">
                @if (selectable()) {
                  <td class="pick" [attr.title]="rowLock()(row) || null">
                    <input
                      type="checkbox"
                      class="sr-check"
                      [disabled]="!!rowLock()(row)"
                      [checked]="isPicked(row, index)"
                      (change)="toggle(row, index)"
                      [attr.aria-label]="rowLabel(row, index)"
                    />
                  </td>
                }
                @for (column of columns(); track column.key) {
                  <td [class]="column.cellClass?.(row) ?? ''" [class.num]="numeric(column)" [class.keep]="column.kind === 'date' || column.kind === 'code'" [class.pin]="column.pinned">
                    @if (templates().get(column.key) ?? templates().get('*'); as cell) {
                      <ng-container *ngTemplateOutlet="cell; context: { $implicit: row, index: index, key: column.key }" />
                    } @else if (column.kind === 'code') {
                      <bdi class="mono">{{ text(column, row) }}</bdi>
                    } @else {
                      {{ text(column, row) }}
                    }
                  </td>
                }
              </tr>
            }
          }
        </tbody>

        @if (totals(); as sums) {
          @if (rows().length && !error()) {
            <tfoot>
              <tr>
                @if (selectable()) {
                  <td></td>
                }
                @for (column of columns(); track column.key; let first = $first) {
                  <td [class.num]="numeric(column)">
                    @if (sums[column.key] !== undefined) {
                      {{ format(column.kind, sums[column.key], column) }}
                    } @else if (first) {
                      {{ totalsLabel() }}
                    }
                  </td>
                }
              </tr>
            </tfoot>
          }
        }
      </table>
    </div>

    @if (hasFooter()) {
      <div class="sr-tfoot">
        <span><ng-content select="[srTableNote]" /></span>
        @if (total() !== null) {
          <sr-pager
            [page]="page()"
            [pageSize]="pageSize()"
            [total]="total() ?? 0"
            [pageSizes]="pageSizes()"
            (pageChange)="pageChange.emit($event)"
            (pageSizeChange)="pageSizeChange.emit($event)"
          />
        }
      </div>
    }
  `,
  styles: `
    :host {
      display: block;
      min-inline-size: 0;
      border-radius: var(--sr-radius-card);
      border: 1px solid var(--sr-surface-border);
      background: var(--sr-surface);
      box-shadow: var(--sr-surface-shadow);
      overflow: hidden;
    }
    .state td {
      padding: 0;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Table<T> {
  private readonly language = inject(LanguageService);

  /** What the table lists, for screen readers («فواتير البيع»). */
  readonly caption = input.required<string>();
  readonly columns = input.required<readonly TableColumn<T>[]>();
  readonly rows = input.required<readonly T[]>();
  /** The row's id; `row.id` when left out. */
  readonly rowKey = input<(row: T) => RowKey>(defaultKey);
  /** A row's background (`err` for a row with an error, `grp` for a group heading). */
  readonly rowTone = input<(row: T) => RowTone>(() => '');

  readonly loading = input(false, { transform: booleanAttribute });
  readonly error = input<ApiError | null>(null);
  /** The error title in the screen's words («مقدرناش نجيب فواتير البيع»). */
  readonly errorHeading = input('');
  /** The empty title in the screen's words («مفيش فواتير بالفلاتر دي»). */
  readonly emptyHeading = input('');
  readonly emptyMessage = input('');

  /** A check box on every row; the picked keys are in `selection` (they stay across pages). */
  readonly selectable = input(false, { transform: booleanAttribute });
  readonly selection = model<readonly RowKey[]>([]);
  /** Why a row can't be picked; '' = it can. */
  readonly rowLock = input<(row: T) => string>(() => '');
  /** What a row's check box calls it; its key when left out. */
  readonly rowName = input<(row: T) => RowKey>();

  /** Sums under the columns, by column key, formatted like the column. */
  readonly totals = input<Readonly<Record<string, unknown>> | null>(null);
  readonly totalsLabel = input($localize`:@@table.totals:الإجمالي`);

  /** The current page, from 1. */
  readonly page = input(1, { transform: numberAttribute });
  readonly pageSize = input(DEFAULT_PAGE_SIZE, { transform: numberAttribute });
  /** All matching rows (`totalCount`); null hides the pager (the table shows all its rows). */
  readonly total = input<number | null>(null);
  readonly pageSizes = input<readonly number[]>(PAGE_SIZES);

  /** Below this width the table scrolls sideways instead of squeezing (the mockups use 760–900px). */
  readonly minWidth = input('760px');
  /** The most the rows take before they scroll under the header; empty = fit the window. */
  readonly maxHeight = input('');

  readonly retry = output<void>();
  readonly pageChange = output<number>();
  readonly pageSizeChange = output<number>();

  private readonly cells = contentChildren(CellDef);
  private readonly notes = contentChildren(TableNote);

  protected readonly templates = computed(() => {
    const map = new Map<string, TemplateRef<CellContext<T>>>();
    for (const cell of this.cells()) {
      map.set(cell.srCell(), cell.template as TemplateRef<CellContext<T>>);
    }
    return map;
  });

  protected readonly span = computed(() => this.columns().length + (this.selectable() ? 1 : 0));
  protected readonly placeholders = computed(() => Array.from({ length: this.span() }));
  protected readonly skeletonRows = Array.from({ length: SKELETON_ROWS });
  protected readonly hasFooter = computed(() => this.total() !== null || this.notes().length > 0);

  /** The keys of the page's rows that may be picked. */
  protected readonly pageKeys = computed(() =>
    this.rows().flatMap((row, index) => (this.rowLock()(row) ? [] : [this.keyOf(row, index)])),
  );
  private readonly picked = computed(() => new Set(this.selection()));
  protected readonly allPicked = computed(() => this.pageKeys().length > 0 && this.pageKeys().every((key) => this.picked().has(key)));
  protected readonly somePicked = computed(() => !this.allPicked() && this.pageKeys().some((key) => this.picked().has(key)));

  protected keyOf(row: T, index: number): RowKey {
    return this.rowKey()(row) ?? index;
  }

  protected numeric(column: TableColumn<T>): boolean {
    return column.kind === 'number' || column.kind === 'money';
  }

  protected isPicked(row: T, index: number): boolean {
    return this.picked().has(this.keyOf(row, index));
  }

  /** «حدد الصف INV-1038», and why it can't be picked. */
  protected rowLabel(row: T, index: number): string {
    const name = this.rowName()?.(row) ?? this.keyOf(row, index);
    const label = $localize`:@@table.selectRow:حدد الصف ${name}:key:`;
    const lock = this.rowLock()(row);
    return lock ? `${label}: ${lock}` : label;
  }

  protected toggle(row: T, index: number): void {
    const key = this.keyOf(row, index);
    this.selection.update((keys) => (keys.includes(key) ? keys.filter((k) => k !== key) : [...keys, key]));
  }

  protected toggleAll(): void {
    const page = this.pageKeys();
    this.selection.update((keys) =>
      this.allPicked() ? keys.filter((key) => !page.includes(key)) : [...keys, ...page.filter((key) => !keys.includes(key))],
    );
  }

  /** The cell's text, formatted by the column's kind. */
  protected text(column: TableColumn<T>, row: T): string {
    const value = column.value ? column.value(row) : (row as Record<string, unknown>)[column.key];
    return this.format(column.kind, value, column);
  }

  protected format(kind: ColumnKind | undefined, value: unknown, column: TableColumn<T>): string {
    if (value === null || value === undefined) {
      return '';
    }
    const locale = this.language.intlLocale();
    switch (kind) {
      case 'number':
        return typeof value === 'number' ? formatNumber(locale, value) : String(value);
      case 'money':
        return typeof value === 'number' ? formatMoney(locale, value) : String(value);
      case 'date':
        return typeof value === 'string' || value instanceof Date ? formatDate(locale, value, column.dateStyle ?? 'date') : String(value);
      default:
        return String(value);
    }
  }
}

function defaultKey<T>(row: T): RowKey {
  return (row as { id?: RowKey }).id as RowKey;
}
