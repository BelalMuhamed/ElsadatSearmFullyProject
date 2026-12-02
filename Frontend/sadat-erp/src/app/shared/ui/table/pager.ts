import { ChangeDetectionStrategy, Component, computed, inject, input, numberAttribute, output } from '@angular/core';
import { LanguageService } from '../../../core/i18n/language.service';
import { formatNumber } from '../../pipes/format.pipes';
import { Button } from '../button/button';
import { DEFAULT_PAGE_SIZE, PAGE_SIZES } from './table.models';

/**
 * The count and page buttons under a list (rule 8): «١–٢٥ من ١٤٢», previous / next, and the page
 * size. Pages start at 1, like `PagedResult` (D23). The count is announced when it changes.
 *
 * ```html
 * <sr-pager [page]="page()" [pageSize]="pageSize()" [total]="total()" (pageChange)="…" (pageSizeChange)="…" />
 * ```
 */
@Component({
  selector: 'sr-pager',
  imports: [Button],
  template: `
    @if (total() > 0) {
      <span class="count" aria-live="polite" i18n="@@pager.range">{{ from() }}–{{ to() }} من {{ totalText() }}</span>
    }
    @if (total() > pageSizes()[0]) {
      <label class="size">
        <span i18n="@@pager.pageSize">في الصفحة</span>
        <select [value]="pageSize()" (change)="changeSize($event)">
          @for (size of pageSizes(); track size) {
            <option [value]="size" [selected]="size === pageSize()">{{ sizeText(size) }}</option>
          }
        </select>
      </label>
    }
    @if (pages() > 1) {
      <span class="nav">
        <button
          srButton
          variant="ghost"
          size="sm"
          type="button"
          [disabled]="page() <= 1"
          (click)="pageChange.emit(page() - 1)"
          i18n-aria-label="@@pager.previous"
          aria-label="الصفحة اللي قبلها"
        >
          <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true"><path d="m9 6 6 6-6 6" /></svg>
        </button>
        <button
          srButton
          variant="ghost"
          size="sm"
          type="button"
          [disabled]="page() >= pages()"
          (click)="pageChange.emit(page() + 1)"
          i18n-aria-label="@@pager.next"
          aria-label="الصفحة اللي بعدها"
        >
          <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true"><path d="m15 6-6 6 6 6" /></svg>
        </button>
      </span>
    }
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      flex-wrap: wrap;
      gap: 12px;
    }
    .count {
      font-variant-numeric: tabular-nums;
    }
    .size {
      display: inline-flex;
      align-items: center;
      gap: 6px;
    }
    select {
      block-size: 30px;
      padding: 0 6px;
      border-radius: 8px;
      border: 1px solid var(--sr-control-border);
      background: var(--sr-control-bg);
      color: var(--sr-text-control);
      font: 600 12px var(--sr-font);
    }
    .nav {
      display: inline-flex;
      gap: 4px;
    }
    svg {
      fill: none;
      stroke: currentColor;
      stroke-width: 2;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
    /* The arrows point the way the pages go: right is «before» in Arabic, left in English. */
    :host-context([dir='ltr']) svg {
      transform: scaleX(-1);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Pager {
  private readonly language = inject(LanguageService);

  /** The current page, from 1. */
  readonly page = input(1, { transform: numberAttribute });
  readonly pageSize = input(DEFAULT_PAGE_SIZE, { transform: numberAttribute });
  /** All the rows that match the filters (`totalCount`). */
  readonly total = input(0, { transform: numberAttribute });
  readonly pageSizes = input<readonly number[]>(PAGE_SIZES);

  /** The page the user asked for. */
  readonly pageChange = output<number>();
  /** The page size the user picked; the list goes back to page 1. */
  readonly pageSizeChange = output<number>();

  protected readonly pages = computed(() => Math.max(1, Math.ceil(this.total() / this.pageSize())));
  protected readonly from = computed(() => this.number(Math.min(this.total(), (this.page() - 1) * this.pageSize() + 1)));
  protected readonly to = computed(() => this.number(Math.min(this.total(), this.page() * this.pageSize())));
  protected readonly totalText = computed(() => this.number(this.total()));

  protected sizeText(size: number): string {
    return this.number(size);
  }

  protected changeSize(event: Event): void {
    this.pageSizeChange.emit(Number((event.target as HTMLSelectElement).value));
  }

  private number(value: number): string {
    return formatNumber(this.language.intlLocale(), value, 0);
  }
}
