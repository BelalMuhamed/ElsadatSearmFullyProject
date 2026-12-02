import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  TemplateRef,
  ViewContainerRef,
  afterNextRender,
  booleanAttribute,
  computed,
  inject,
  input,
  viewChild,
} from '@angular/core';

/** Button look: `primary` is the single gold action of a screen (README §2.4 rule 1). */
export type ButtonVariant = 'primary' | 'secondary' | 'danger' | 'ghost' | 'text';
export type ButtonSize = 'sm' | 'md' | 'lg';

let nextReasonId = 0;

/**
 * The design's `.btn` on a real `<button>` or `<a>`, so `type`, forms and `routerLink` keep working.
 *
 * Locked with a reason (rule 5): `disabledReason` keeps the button focusable (`aria-disabled`),
 * blocks its clicks, and writes the reason right after it, linked with `aria-describedby`.
 * `loading` blocks clicks too (no double submit) and shows a spinner.
 *
 * ```html
 * <button srButton variant="primary" [disabledReason]="confirmBlockedReason()">أكّد الفاتورة</button>
 * ```
 */
@Component({
  // Attribute selector on purpose: the host must stay a native button/link (FE-S3).
  // eslint-disable-next-line @angular-eslint/component-selector
  selector: 'button[srButton], a[srButton]',
  template: `
    @if (loading()) {
      <span class="spinner" aria-hidden="true"></span>
    }
    <ng-content />
    <ng-template #reasonTemplate>
      @if (disabledReason()) {
        <span class="reason" [id]="reasonId">{{ disabledReason() }}</span>
      }
    </ng-template>
  `,
  styleUrl: './button.scss',
  host: {
    class: 'sr-btn',
    '[class.primary]': "variant() === 'primary'",
    '[class.danger]': "variant() === 'danger'",
    '[class.ghost]': "variant() === 'ghost'",
    '[class.text]': "variant() === 'text'",
    '[class.sm]': "size() === 'sm'",
    '[class.lg]': "size() === 'lg'",
    '[class.block]': 'block()',
    '[class.locked]': 'blocked()',
    '[attr.aria-disabled]': 'blocked() ? "true" : null',
    '[attr.aria-busy]': 'loading() ? "true" : null',
    '[attr.aria-describedby]': 'disabledReason() ? reasonId : null',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Button {
  readonly variant = input<ButtonVariant>('secondary');
  readonly size = input<ButtonSize>('md');
  /** Full width. */
  readonly block = input(false, { transform: booleanAttribute });
  /** Shows a spinner and ignores clicks until the work is done. */
  readonly loading = input(false, { transform: booleanAttribute });
  /** Why the action is not allowed now; empty = allowed. Shown next to the button. */
  readonly disabledReason = input<string | null | undefined>('');

  protected readonly reasonId = `sr-btn-reason-${nextReasonId++}`;
  protected readonly blocked = computed(() => this.loading() || !!this.disabledReason());

  private readonly reasonTemplate = viewChild.required<TemplateRef<unknown>>('reasonTemplate');

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const container = inject(ViewContainerRef);

    // Capture phase on the button itself runs before the screen's own (click) handler,
    // and preventDefault also stops a form submit or a link navigation.
    host.addEventListener(
      'click',
      (event) => {
        if (this.blocked()) {
          event.preventDefault();
          event.stopImmediatePropagation();
        }
      },
      true,
    );

    // The reason must sit outside the button (inside, it would become part of the button's name),
    // so its template is stamped into the host's container, which places it right after the button.
    afterNextRender(() => container.createEmbeddedView(this.reasonTemplate()));
  }
}
