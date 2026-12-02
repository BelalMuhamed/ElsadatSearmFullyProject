import { Directionality } from '@angular/cdk/bidi';
import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, input, model } from '@angular/core';
import { rovingIndex } from '../roving';

/** One choice of a segmented control. */
export interface SegOption<T extends string = string> {
  value: T;
  label: string;
}

/**
 * Pick one of two to four choices (`.seg`), e.g. A4 / A5 / no print. A radio group: one tab stop,
 * arrow keys move and select.
 *
 * ```html
 * <sr-seg i18n-ariaLabel ariaLabel="مقاس الطباعة" [options]="sizes" [(value)]="size" />
 * ```
 */
@Component({
  selector: 'sr-seg',
  template: `
    @for (option of options(); track option.value; let i = $index) {
      <button
        type="button"
        role="radio"
        [attr.aria-checked]="option.value === value()"
        [tabIndex]="i === focusIndex() ? 0 : -1"
        (click)="value.set(option.value)"
        (keydown)="onKey($event, i)"
      >
        {{ option.label }}
      </button>
    }
  `,
  styles: `
    :host {
      display: inline-flex;
      padding: 3px;
      border-radius: var(--sr-radius-control);
      border: 1px solid var(--sr-control-border);
      background: var(--sr-seg-bg);
    }
    button {
      flex: 1;
      block-size: 34px;
      padding: 0 14px;
      border: 0;
      border-radius: 9px;
      background: transparent;
      color: var(--sr-text-dim);
      font-weight: 600;
      font-size: 13px;
      white-space: nowrap;
      cursor: pointer;
    }
    button[aria-checked='true'] {
      background: var(--sr-seg-active-bg);
      color: var(--sr-seg-active-text);
      font-weight: 700;
    }
  `,
  host: {
    role: 'radiogroup',
    '[attr.aria-label]': 'ariaLabel() || null',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Seg<T extends string = string> {
  readonly options = input.required<readonly SegOption<T>[]>();
  readonly value = model<T | null>(null);
  /** What is being chosen (read by screen readers). */
  readonly ariaLabel = input('');

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly dir = inject(Directionality);

  /** The selected choice takes the tab stop; with none selected, the first one. */
  protected readonly focusIndex = computed(() => Math.max(0, this.options().findIndex((o) => o.value === this.value())));

  protected onKey(event: KeyboardEvent, index: number): void {
    const next = rovingIndex(event.key, index, this.options().length, this.dir.value === 'rtl');
    if (next === null) return;
    event.preventDefault();
    this.value.set(this.options()[next].value);
    this.host.querySelectorAll('button')[next]?.focus();
  }
}
