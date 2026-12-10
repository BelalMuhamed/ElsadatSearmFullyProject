import { ChangeDetectionStrategy, Component, Directive, ElementRef, booleanAttribute, computed, inject, input, signal } from '@angular/core';

let nextFieldId = 0;

/**
 * A labelled form field (README §2.4 rule 3): the label above, a red `*` when required, a hint and
 * the error under the control in words. The screen passes the error text (D55); the field wires
 * the ids and ARIA onto the `srInput` control inside it. Something marked `srFieldAction` sits on
 * the label's row, on the end side (e.g. «نسيت كلمة المرور؟», «رجّع للأصلي»).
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
    <div class="top">
      <label class="lbl" [for]="controlId()">
        {{ label() }}
        @if (required()) {
          <span class="req" aria-hidden="true">*</span>
        }
      </label>
      <ng-content select="[srFieldAction]" />
    </div>
    <ng-content />
    @if (hint()) {
      <span class="hint" [id]="hintId()">{{ hint() }}</span>
    }
    @if (error()) {
      <span class="errt" [id]="errorId()">{{ error() }}</span>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 6px;
      min-inline-size: 0;
    }
    .top {
      display: flex;
      align-items: baseline;
      justify-content: space-between;
      gap: 10px;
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

  private readonly generatedId = `sr-field-${nextFieldId++}`;
  private readonly ownId = signal<string | null>(null);
  /** The control's id: its own when it has one, else a generated one. */
  readonly controlId = computed(() => this.ownId() ?? this.generatedId);
  protected readonly hintId = computed(() => `${this.controlId()}-hint`);
  protected readonly errorId = computed(() => `${this.controlId()}-error`);

  /** Ids the control is described by: the hint, then the error. */
  readonly describedBy = computed(() => {
    const ids = [this.hint() ? this.hintId() : '', this.error() ? this.errorId() : ''].filter(Boolean);
    return ids.length ? ids.join(' ') : null;
  });

  /**
   * Called by the `srInput` inside: keeps the control's own id (pages and tests may rely on it),
   * or returns the generated one for it to use.
   */
  connect(controlId: string): string {
    if (controlId) this.ownId.set(controlId);
    return this.controlId();
  }
}

/**
 * The design's `.inp` on a native input, select or textarea. Inside an `sr-field` it also takes the
 * field's id, description, required and invalid state.
 *
 * It keeps its own id; inside a field without one it takes a generated id so the label points at it.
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
  // In a field, its error text decides: Signal Forms also sets `invalid`, from the first moment, and an
  // empty required box must not start red.
  protected readonly isInvalid = computed(() => (this.field ? !!this.field.error() : this.invalid()));

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    if (this.field) host.id = this.field.connect(host.id);
  }
}
