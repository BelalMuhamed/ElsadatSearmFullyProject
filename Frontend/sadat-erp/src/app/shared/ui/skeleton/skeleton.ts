import { ChangeDetectionStrategy, Component, computed, input, numberAttribute } from '@angular/core';

/** Widths that make a few lines look like text, not a barcode. */
const LINE_WIDTHS = ['92%', '78%', '85%', '64%', '88%', '72%'];

/**
 * The loading state (screen 14 «تحميل»): grey bars where the content will be, so the page keeps
 * its shape. `lines` bars, or one block of `height`. Screen readers hear «بيحمّل…» once.
 * The table's own loading rows (FE-S4) are built from these bars.
 *
 * ```html
 * @if (loading()) { <sr-skeleton [lines]="4" /> }
 * ```
 */
@Component({
  selector: 'sr-skeleton',
  template: `
    <span class="sr-only" i18n="@@state.loading">بيحمّل…</span>
    @if (height()) {
      <span class="bar" aria-hidden="true" [style.block-size]="height()"></span>
    } @else {
      @for (width of widths(); track $index) {
        <span class="bar line" aria-hidden="true" [style.inline-size]="width"></span>
      }
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 10px;
    }
    .bar {
      display: block;
      border-radius: 8px;
      background: linear-gradient(90deg, var(--sr-bar-track) 0%, var(--sr-line-strong) 50%, var(--sr-bar-track) 100%);
      background-size: 200% 100%;
      animation: shimmer 1.4s ease-in-out infinite;
    }
    .line {
      block-size: 12px;
    }
    @keyframes shimmer {
      from {
        background-position: 100% 0;
      }
      to {
        background-position: -100% 0;
      }
    }
    @media (prefers-reduced-motion: reduce) {
      .bar {
        animation: none;
      }
    }
  `,
  host: { role: 'status' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Skeleton {
  /** Number of text lines (ignored when `height` is set). */
  readonly lines = input(3, { transform: numberAttribute });
  /** One block of this height instead of lines, e.g. `120px` for a chart. */
  readonly height = input('');

  protected readonly widths = computed(() => Array.from({ length: this.lines() }, (_, i) => LINE_WIDTHS[i % LINE_WIDTHS.length]));
}
