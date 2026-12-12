import { CdkMenu, CdkMenuItemRadio, CdkMenuTrigger } from '@angular/cdk/menu';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  input,
  model,
  numberAttribute,
  output,
} from '@angular/core';
import { DateInput } from '../date/date-input';
import { IsoDay } from '../date/days';

/** One choice of a filter list («مؤكدة»). */
export interface FilterOption {
  readonly value: string;
  readonly label: string;
}

/**
 * The row of filters above a table (rule 8): search first, then the lists and switches. It wraps
 * on a narrow screen. Screen readers find it as the list's search area.
 *
 * ```html
 * <sr-filter-bar i18n-label label="فلاتر فواتير البيع">
 *   <sr-search … /> <sr-filter-select … /> <sr-filter-toggle … />
 * </sr-filter-bar>
 * ```
 */
@Component({
  selector: 'sr-filter-bar',
  template: `<ng-content />`,
  styles: `
    :host {
      display: flex;
      align-items: center;
      flex-wrap: wrap;
      gap: 10px;
    }
  `,
  host: { role: 'search', '[attr.aria-label]': 'label() || null' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FilterBar {
  readonly label = input('');
}

/**
 * The search box of a list (`.search`): «رقم الفاتورة أو اسم العميل». It tells the list after the
 * user stops typing for `delay` ms, or at once on Enter, so the API is not called on every key.
 *
 * ```html
 * <sr-search i18n-label label="رقم الفاتورة أو العميل" [value]="list.filter('search')"
 *            (searched)="list.setFilter('search', $event)" />
 * ```
 */
@Component({
  selector: 'sr-search',
  template: `
    <label>
      <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true"><path d="M11 4a7 7 0 1 1 0 14 7 7 0 0 1 0-14zM20 20l-3.5-3.5" /></svg>
      <span class="sr-only">{{ label() }}</span>
      <input type="search" [value]="value()" [placeholder]="placeholder() || label()" (input)="typed($event)" (keydown.enter)="now($event)" />
    </label>
  `,
  styles: `
    :host {
      display: block;
      flex: 1 1 260px;
      max-inline-size: 420px;
    }
    label {
      display: flex;
      align-items: center;
      gap: 8px;
      block-size: 40px;
      padding: 0 12px;
      border-radius: var(--sr-radius-control);
      border: 1px solid var(--sr-control-border);
      background: var(--sr-control-bg);
      color: var(--sr-text-dim);
    }
    label:focus-within {
      border-color: var(--sr-input-focus-border);
      box-shadow: 0 0 0 3px var(--sr-input-focus-ring);
    }
    input {
      flex: 1;
      min-inline-size: 0;
      border: 0;
      background: transparent;
      outline: none;
      color: var(--sr-text);
      font: 500 13px var(--sr-font);
    }
    input::placeholder {
      color: var(--sr-input-placeholder);
    }
    svg {
      flex: none;
      fill: none;
      stroke: currentColor;
      stroke-width: 2;
      stroke-linecap: round;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Search {
  /** What can be searched; the field's name for screen readers and the placeholder. */
  readonly label = input.required<string>();
  /** A longer hint inside the box; the label when empty. */
  readonly placeholder = input('');
  /** The text in effect (from the list's URL). */
  readonly value = input('');
  /** Quiet time after the last key before searching. */
  readonly delay = input(300, { transform: numberAttribute });

  /** The trimmed text to search for. */
  readonly searched = output<string>();

  private timer: ReturnType<typeof setTimeout> | undefined;

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  protected typed(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    clearTimeout(this.timer);
    this.timer = setTimeout(() => this.emit(text), this.delay());
  }

  protected now(event: Event): void {
    clearTimeout(this.timer);
    this.emit((event.target as HTMLInputElement).value);
  }

  private emit(text: string): void {
    const trimmed = text.trim();
    if (trimmed !== this.value()) {
      this.searched.emit(trimmed);
    }
  }
}

/**
 * A filter that picks one value from a short list (`.filter`): «الحالة: الكل ▾». It opens a menu
 * (arrow keys, Enter, Esc); «الكل» clears it. The button turns gold-edged while a value is set.
 *
 * ```html
 * <sr-filter-select i18n-label label="الحالة" [options]="statuses" [value]="list.filter('status')"
 *                   (valueChange)="list.setFilter('status', $event)" />
 * ```
 */
@Component({
  selector: 'sr-filter-select',
  imports: [CdkMenuTrigger, CdkMenu, CdkMenuItemRadio],
  template: `
    <button type="button" class="sr-filter" [class.on]="!!value()" [cdkMenuTriggerFor]="menu">
      {{ label() }}: {{ current() }}
      <svg width="12" height="12" viewBox="0 0 24 24" aria-hidden="true"><path d="m6 9 6 6 6-6" /></svg>
    </button>
    <ng-template #menu>
      <div class="sr-menu" cdkMenu>
        <button type="button" cdkMenuItemRadio [cdkMenuItemChecked]="!value()" (cdkMenuItemTriggered)="pick(null)">
          {{ allLabel() }}
        </button>
        @for (option of options(); track option.value) {
          <button type="button" cdkMenuItemRadio [cdkMenuItemChecked]="option.value === value()" (cdkMenuItemTriggered)="pick(option.value)">
            {{ option.label }}
          </button>
        }
      </div>
    </ng-template>
  `,
  styles: `
    svg {
      fill: none;
      stroke: currentColor;
      stroke-width: 2.4;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FilterSelect {
  /** The filter's name («الحالة»). */
  readonly label = input.required<string>();
  readonly options = input.required<readonly FilterOption[]>();
  /** The picked value; null = all. */
  readonly value = model<string | null>(null);
  /** The «no filter» choice. */
  readonly allLabel = input($localize`:@@filter.all:الكل`);

  protected readonly current = computed(() => this.options().find((option) => option.value === this.value())?.label ?? this.allLabel());

  protected pick(value: string | null): void {
    this.value.set(value);
  }
}

/**
 * A filter that is on or off (`.filter.on`): «تحت الحد الأدنى بس». While on it shows ✕ to turn it
 * off; screen readers hear it as a pressed button.
 *
 * ```html
 * <sr-filter-toggle i18n-label label="علينا ليهم بس" [on]="list.filter('owed') === 'true'"
 *                   (onChange)="list.setFilter('owed', $event ? 'true' : null)" />
 * ```
 */
@Component({
  selector: 'sr-filter-toggle',
  template: `
    <button type="button" class="sr-filter" [class.on]="on()" [attr.aria-pressed]="on()" (click)="on.set(!on())">
      {{ label() }}
      @if (on()) {
        <svg width="12" height="12" viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18" /></svg>
      }
    </button>
  `,
  styles: `
    svg {
      fill: none;
      stroke: currentColor;
      stroke-width: 2.4;
      stroke-linecap: round;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FilterToggle {
  readonly label = input.required<string>();
  readonly on = model(false);
}

/**
 * A list's date filter (D105): «من» and «لحد» as two `sr-date` boxes in the filter bar, each
 * clearable (empty = no limit on that side). «لحد» can't be picked before «من», and the reverse.
 * The list keeps both in its URL as `from`/`to` (D58).
 *
 * ```html
 * <sr-filter-dates i18n-label label="إمتى" [from]="list.filter('from') || null" [to]="list.filter('to') || null"
 *                  (fromChange)="list.setFilter('from', $event)" (toChange)="list.setFilter('to', $event)" />
 * ```
 */
@Component({
  selector: 'sr-filter-dates',
  imports: [DateInput],
  template: `
    <span class="side">
      <span class="name" aria-hidden="true">{{ fromText }}</span>
      <sr-date compact [(value)]="from" [maxDate]="to() ?? maxDate()" [placeholder]="anyDay" [ariaLabel]="label() + ': ' + fromText" />
    </span>
    <span class="side">
      <span class="name" aria-hidden="true">{{ toText }}</span>
      <sr-date compact [(value)]="to" [minDate]="from()" [maxDate]="maxDate()" [placeholder]="anyDay" [ariaLabel]="label() + ': ' + toText" />
    </span>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      flex-wrap: wrap;
      gap: 8px;
    }
    .side {
      display: inline-flex;
      align-items: center;
      gap: 6px;
    }
    .name {
      color: var(--sr-text-soft);
      font: 600 12.5px var(--sr-font);
    }
    sr-date {
      inline-size: 170px;
    }
  `,
  host: { role: 'group', '[attr.aria-label]': 'label()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FilterDates {
  /** What the days are of («إمتى»), for screen readers. */
  readonly label = input.required<string>();
  /** The first day, included; null = from the start. */
  readonly from = model<IsoDay | null>(null);
  /** The last day, included; null = up to now. */
  readonly to = model<IsoDay | null>(null);
  /** The last day that can be picked on either side (e.g. today for things that already happened). */
  readonly maxDate = input<IsoDay | null>(null);

  protected readonly fromText = $localize`:@@filter.from:من`;
  protected readonly toText = $localize`:@@filter.to:لحد`;
  protected readonly anyDay = $localize`:@@filter.anyDay:أي يوم`;
}
