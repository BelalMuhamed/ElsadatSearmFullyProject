import { CdkTrapFocus } from '@angular/cdk/a11y';
import { Directionality } from '@angular/cdk/bidi';
import { DOCUMENT } from '@angular/common';
import { CdkConnectedOverlay, ConnectedPosition } from '@angular/cdk/overlay';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  booleanAttribute,
  computed,
  inject,
  input,
  model,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { FormValueControl } from '@angular/forms/signals';
import { LanguageService } from '../../../core/i18n/language.service';
import { Field } from '../field/field';
import { IsoDay, WEEK_DAYS, addDays, addMonths, clampDay, formatDay, monthWeeks, parseDay, today, weekdayIndex, weekdayNames } from './days';

const MONTHS_IN_YEAR = 12;
/** The gap between the box and the calendar, in pixels. */
const GAP = 6;

/**
 * A day picker (D104): a box that shows the day in words in the interface language
 * («٢٠ مارس ٢٠٢٦») and opens a month calendar under it, weeks from Saturday. Its value is the
 * API's `yyyy-MM-dd` or null. Works with Signal Forms (`[formField]`) or alone with `[(value)]`;
 * inside an `sr-field` it takes the label and the error, like `srInput`.
 *
 * Keyboard: ↓ / Enter / Space open; in the calendar the arrows move a day or a week (← is the next
 * day in Arabic), Home/End the week's ends, PageUp/PageDown a month (with Shift a year), Enter
 * picks, Esc closes. A box that isn't `required` has «✕» to empty it.
 *
 * ```html
 * <sr-field label="من" required [error]="errorOf(form.fromDate)">
 *   <sr-date [formField]="form.fromDate" />
 * </sr-field>
 * ```
 */
@Component({
  selector: 'sr-date',
  imports: [CdkConnectedOverlay, CdkTrapFocus],
  templateUrl: './date-input.html',
  styleUrl: './date-input.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DateInput implements FormValueControl<IsoDay | null> {
  private readonly language = inject(LanguageService);
  private readonly direction = inject(Directionality);
  private readonly injector = inject(Injector);
  private readonly document = inject(DOCUMENT);
  protected readonly field = inject(Field, { optional: true });

  /** The day, `yyyy-MM-dd`; null = none. */
  readonly value = model<IsoDay | null>(null);
  readonly disabled = input(false, { transform: booleanAttribute });
  /** Without it the box has «✕» to empty it. */
  readonly required = input(false, { transform: booleanAttribute });
  /** Red without a field (e.g. in a table row with its own error text). */
  readonly invalid = input(false, { transform: booleanAttribute });
  /** The first day that can be picked. */
  readonly minDate = input<IsoDay | null>(null);
  /** The last day that can be picked. */
  readonly maxDate = input<IsoDay | null>(null);
  /** The day the calendar opens on while the box is empty; default today. */
  readonly openAt = input<IsoDay | null>(null);
  readonly placeholder = input($localize`:@@date.placeholder:اختار يوم`);
  /** The box's name for screen readers when it isn't inside an `sr-field`. */
  readonly ariaLabel = input('');
  /** The filter bar's height (36px, like `.sr-filter`) instead of a form field's. */
  readonly compact = input(false, { transform: booleanAttribute });

  /** The user left the box (Signal Forms marks the field touched). */
  readonly touch = output<void>();

  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  private readonly calendar = viewChild<ElementRef<HTMLElement>>('calendar');

  /** The trigger's id: the field's, so its label points at it. */
  protected readonly controlId = this.field?.connect('') ?? null;
  // In a field, its error text decides (same as `srInput`): an empty required box must not start red.
  protected readonly isInvalid = computed(() => (this.field ? !!this.field.error() : this.invalid()));

  protected readonly open = signal(false);
  /** The day with the keyboard focus in the calendar; its month is the one shown. */
  protected readonly cursor = signal<IsoDay>(today());
  protected readonly today = today();

  private readonly locale = computed(() => this.language.intlLocale());
  protected readonly shown = computed(() => formatDay(this.locale(), this.value()));
  protected readonly canClear = computed(() => !this.required() && !this.disabled() && !!this.value());

  protected readonly monthTitle = computed(() => formatDay(this.locale(), this.cursor(), { month: 'long', year: 'numeric' }));
  protected readonly weeks = computed(() => {
    const date = parseDay(this.cursor())!;
    return monthWeeks(date.getUTCFullYear(), date.getUTCMonth());
  });
  protected readonly weekdays = computed(() => {
    const long = weekdayNames(this.locale(), 'long');
    return weekdayNames(this.locale(), 'narrow').map((short, index) => ({ short, long: long[index] }));
  });
  protected readonly todayAllowed = computed(() => !this.outOfRange(this.today));

  protected readonly positions: ConnectedPosition[] = [
    { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: GAP },
    { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -GAP },
    { originX: 'end', originY: 'bottom', overlayX: 'end', overlayY: 'top', offsetY: GAP },
    { originX: 'end', originY: 'top', overlayX: 'end', overlayY: 'bottom', offsetY: -GAP },
  ];

  protected readonly calendarLabel = $localize`:@@date.calendar:اختار اليوم`;
  protected readonly previousLabel = $localize`:@@date.previousMonth:الشهر اللي فات`;
  protected readonly nextLabel = $localize`:@@date.nextMonth:الشهر الجاي`;
  protected readonly clearLabel = $localize`:@@date.clear:امسح التاريخ`;

  /** Called by Signal Forms when the field is focused (e.g. the first invalid one after a submit). */
  focus(options?: FocusOptions): void {
    this.trigger().nativeElement.focus(options);
  }

  protected dayLabel(day: IsoDay): string {
    return formatDay(this.locale(), day, { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
  }

  protected dayNumber(day: IsoDay): string {
    return formatDay(this.locale(), day, { day: 'numeric' });
  }

  protected outOfRange(day: IsoDay): boolean {
    return clampDay(day, this.minDate(), this.maxDate()) !== day;
  }

  protected toggle(): void {
    if (this.open()) {
      this.open.set(false);
    } else {
      this.show();
    }
  }

  private show(): void {
    if (this.disabled()) {
      return;
    }
    this.cursor.set(clampDay(this.value() ?? this.openAt() ?? this.today, this.minDate(), this.maxDate()));
    this.open.set(true);
    this.focusCursor();
  }

  /** ↓, Enter and Space open the calendar from the box. */
  protected keyOnTrigger(event: KeyboardEvent): void {
    if (event.key === 'ArrowDown' && !this.open()) {
      event.preventDefault();
      this.show();
    }
  }

  protected left(): void {
    if (!this.open()) {
      this.touch.emit();
    }
  }

  /** A click outside closes it; a click on the box is the box's own toggle. */
  protected clickedOutside(event: MouseEvent): void {
    if (!this.trigger().nativeElement.contains(event.target as Node)) {
      this.open.set(false);
      this.touch.emit();
    }
  }

  /** Esc (the overlay detaches itself) or a scroll that moved the box away. */
  protected closed(): void {
    if (!this.open()) {
      return;
    }
    this.open.set(false);
    if (this.calendar()?.nativeElement.contains(this.document.activeElement) ?? true) {
      this.focus();
    }
  }

  protected pick(day: IsoDay): void {
    if (this.outOfRange(day)) {
      return;
    }
    this.value.set(day);
    this.open.set(false);
    this.focus();
  }

  protected clear(): void {
    this.value.set(null);
    this.touch.emit();
    this.focus();
  }

  protected moveMonth(count: number): void {
    this.cursor.set(clampDay(addMonths(this.cursor(), count), this.minDate(), this.maxDate()));
  }

  /** The arrows, Home/End and PageUp/PageDown in the days' grid. */
  protected keyInGrid(event: KeyboardEvent): void {
    const cursor = this.cursor();
    const forward = this.direction.value === 'rtl' ? 'ArrowLeft' : 'ArrowRight';
    const back = this.direction.value === 'rtl' ? 'ArrowRight' : 'ArrowLeft';
    const years = event.shiftKey ? MONTHS_IN_YEAR : 1;
    let next: IsoDay | null = null;
    switch (event.key) {
      case forward:
        next = addDays(cursor, 1);
        break;
      case back:
        next = addDays(cursor, -1);
        break;
      case 'ArrowDown':
        next = addDays(cursor, WEEK_DAYS);
        break;
      case 'ArrowUp':
        next = addDays(cursor, -WEEK_DAYS);
        break;
      case 'Home':
        next = addDays(cursor, -weekdayIndex(cursor));
        break;
      case 'End':
        next = addDays(cursor, WEEK_DAYS - 1 - weekdayIndex(cursor));
        break;
      case 'PageUp':
        next = addMonths(cursor, -years);
        break;
      case 'PageDown':
        next = addMonths(cursor, years);
        break;
    }
    if (next === null) {
      return;
    }
    event.preventDefault();
    this.cursor.set(clampDay(next, this.minDate(), this.maxDate()));
    this.focusCursor();
  }

  private focusCursor(): void {
    afterNextRender(() => this.calendar()?.nativeElement.querySelector<HTMLElement>(`[data-day="${this.cursor()}"]`)?.focus(), {
      injector: this.injector,
    });
  }
}
