import { ChangeDetectionStrategy, Component, ElementRef, booleanAttribute, inject, input, model, output, signal } from '@angular/core';
import { FormValueControl } from '@angular/forms/signals';
import { InputControl } from '../field/field';

/**
 * A password box with the show/hide eye and the Caps Lock warning. Works with Signal Forms
 * (`[formField]`, D84) or alone with `[(value)]`; inside an `sr-field` it takes the label and the error.
 *
 * ```html
 * <sr-field label="كلمة المرور" [error]="errorOf(form.password)">
 *   <sr-password [formField]="form.password" autocomplete="current-password" />
 * </sr-field>
 * ```
 */
@Component({
  selector: 'sr-password',
  imports: [InputControl],
  template: `
    <div class="box">
      <input
        srInput
        ltr
        [class.lg]="lg()"
        [attr.autocomplete]="autocomplete()"
        [type]="visible() ? 'text' : 'password'"
        [disabled]="disabled()"
        [value]="value()"
        (input)="read($event)"
        (keydown)="checkCapsLock($event)"
        (keyup)="checkCapsLock($event)"
        (blur)="left()"
      />
      <button
        type="button"
        class="eye"
        [attr.aria-pressed]="visible()"
        (click)="visible.set(!visible())"
        [attr.aria-label]="visible() ? hideLabel : showLabel"
        [attr.title]="visible() ? hideLabel : showLabel"
      >
        <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true">
          <path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12zM12 9a3 3 0 1 1 0 6 3 3 0 0 1 0-6z" />
          @if (visible()) {
            <path d="M4 4l16 16" />
          }
        </svg>
      </button>
    </div>
    @if (capsLock()) {
      <span class="caps" role="status">
        <svg width="14" height="14" viewBox="0 0 24 24" aria-hidden="true"><path d="M12 4 4 13h4v7h8v-7h4z" /></svg>
        <span i18n="@@login.capsLock">الـ Caps Lock شغّال</span>
      </span>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 6px;
    }
    .box {
      position: relative;
    }
    .sr-inp {
      padding-inline-end: 52px;
    }
    .sr-inp.lg {
      block-size: 48px;
      padding-inline-start: 16px;
      font-size: 15px;
    }
    /* dir=ltr on the input flips its padding: keep the eye on the interface's end side. */
    :host-context([dir='rtl']) .sr-inp {
      padding-inline: 52px 16px;
    }
    /* Edge's own eye: there is one already. */
    .sr-inp::-ms-reveal {
      display: none;
    }
    .eye {
      position: absolute;
      inset-block: 1px;
      inset-inline-end: 4px;
      display: grid;
      place-items: center;
      inline-size: 40px;
      border: 0;
      border-radius: 10px;
      background: transparent;
      color: var(--sr-text-soft);
      cursor: pointer;
    }
    svg {
      fill: none;
      stroke: currentColor;
      stroke-width: 1.75;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
    .caps {
      display: flex;
      align-items: center;
      gap: 6px;
      font-size: 12.5px;
      color: var(--sr-warn);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Password implements FormValueControl<string> {
  readonly value = model('');
  readonly disabled = input(false);
  /** The user left the box (Signal Forms marks the field touched). */
  readonly touch = output<void>();
  /** `current-password` or `new-password`, for the browser's password manager. */
  readonly autocomplete = input<'current-password' | 'new-password'>('current-password');
  /** The taller box of the sign-in screens. */
  readonly lg = input(false, { transform: booleanAttribute });

  protected readonly visible = signal(false);
  protected readonly capsLock = signal(false);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly showLabel = $localize`:@@login.showPassword:إظهار كلمة المرور`;
  protected readonly hideLabel = $localize`:@@login.hidePassword:إخفاء كلمة المرور`;

  /** Called by Signal Forms when the field is focused (e.g. the first invalid one after a submit). */
  focus(options?: FocusOptions): void {
    this.host.querySelector('input')?.focus(options);
  }

  protected read(event: Event): void {
    this.value.set((event.target as HTMLInputElement).value);
  }

  protected left(): void {
    this.capsLock.set(false);
    this.touch.emit();
  }

  /** Shows the Caps Lock warning while it is on (keyboard events only report it). */
  protected checkCapsLock(event: KeyboardEvent): void {
    this.capsLock.set(event.getModifierState?.('CapsLock') ?? false);
  }
}
