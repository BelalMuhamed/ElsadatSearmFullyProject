import { ChangeDetectionStrategy, Component, Directive, ElementRef, booleanAttribute, computed, inject, input } from '@angular/core';

let nextFieldId = 0;

/**
 * A labelled form field (README §2.4 rule 3): the label above, a red `*` when required, a hint and
 * the error under the control in words. The screen passes the error text (D55); the field wires
 * the ids and ARIA onto the `srInput` control inside it.
 *
 * ```html
 * <sr-field label="سعر الوحدة" required [error]="priceError()">
 *   <input srInput inputmode="decimal" [value]="price()" (input)="price.set($any($event.target).value)" />
 * </sr-field>
 * ```
 */
@Component({
  selector: 'sr-field',
  template: `
    <label class="lbl" [for]="controlId">
      {{ label() }}
      @if (required()) {
        <span class="req" aria-hidden="true">*</span>
      }
    </label>
    <ng-content />
    @if (hint()) {
      <span class="hint" [id]="hintId">{{ hint() }}</span>
    }
    @if (error()) {
      <span class="errt" [id]="errorId">{{ error() }}</span>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 6px;
      min-inline-size: 0;
    }
    .lbl {
      font-size: 12.5px;
      font-weight: 600;
      color: var(--sr-text-soft);
    }
    .req {
      color: var(--sr-bad);
    }
    .hint {
      font-size: 11.5px;
      line-height: 1.6;
      color: var(--sr-text-muted);
    }
    .errt {
      font-size: var(--sr-fs-sm);
      color: var(--sr-bad);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Field {
  readonly label = input.required<string>();
  readonly required = input(false, { transform: booleanAttribute });
  /** Help under the control. */
  readonly hint = input('');
  /** The error in words; empty = valid. */
  readonly error = input<string | null | undefined>('');

  private readonly id = nextFieldId++;
  /** Id given to the `srInput` control. */
  readonly controlId = `sr-field-${this.id}`;
  protected readonly hintId = `${this.controlId}-hint`;
  protected readonly errorId = `${this.controlId}-error`;

  /** Ids the control is described by: the hint, then the error. */
  readonly describedBy = computed(() => {
    const ids = [this.hint() ? this.hintId : '', this.error() ? this.errorId : ''].filter(Boolean);
    return ids.length ? ids.join(' ') : null;
  });
}

/**
 * The design's `.inp` on a native input, select or textarea. Inside an `sr-field` it also takes the
 * field's id, description, required and invalid state.
 *
 * Inside a field its id is the field's (so the label points at it); outside one it keeps its own.
 *
 * `ltr` is for codes, phone numbers and user names (Latin, mono). `invalid` marks it red when it
 * is used without a field (e.g. a quantity inside a table row with its own error text).
 */
@Directive({
  selector: 'input[srInput], select[srInput], textarea[srInput]',
  host: {
    class: 'sr-inp',
    '[class.ltr]': 'ltr()',
    '[class.err]': 'isInvalid()',
    '[attr.aria-describedby]': 'field?.describedBy() ?? null',
    '[attr.aria-invalid]': 'isInvalid() ? "true" : null',
    '[attr.aria-required]': 'field?.required() ? "true" : null',
  },
})
export class InputControl {
  readonly ltr = input(false, { transform: booleanAttribute });
  readonly invalid = input(false, { transform: booleanAttribute });

  protected readonly field = inject(Field, { optional: true });
  protected readonly isInvalid = computed(() => this.invalid() || !!this.field?.error());

  constructor() {
    if (this.field) inject<ElementRef<HTMLElement>>(ElementRef).nativeElement.id = this.field.controlId;
  }
}
