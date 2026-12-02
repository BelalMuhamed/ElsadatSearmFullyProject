import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { NoteTone } from '../tones';

/**
 * A message box inside a screen (`.note`): a consequence before a confirm, a warning, a hint.
 * Each tone has its own icon so the meaning doesn't rest on colour alone.
 *
 * ```html
 * <sr-note tone="warn">التأكيد ما بيترجعش غير بقيد عكسي.</sr-note>
 * ```
 */
@Component({
  selector: 'sr-note',
  template: `
    <svg class="icon" width="18" height="18" viewBox="0 0 24 24" aria-hidden="true">
      @switch (tone()) {
        @case ('ok') {
          <path d="M20 6 9 17l-5-5" />
        }
        @case ('warn') {
          <path d="M12 3 2 20h20L12 3zM12 10v4M12 17h.01" />
        }
        @case ('bad') {
          <path d="M12 3a9 9 0 1 1 0 18 9 9 0 0 1 0-18zM15 9l-6 6M9 9l6 6" />
        }
        @default {
          <path d="M12 3a9 9 0 1 1 0 18 9 9 0 0 1 0-18zM12 11v5M12 8h.01" />
        }
      }
    </svg>
    <div class="text"><ng-content /></div>
  `,
  styles: `
    :host {
      display: flex;
      gap: 10px;
      padding: 12px 14px;
      border-radius: 14px;
      border: 1px solid var(--sr-note-neu-border);
      background: var(--sr-note-neu-bg);
      color: var(--sr-note-neu-text);
      font-size: 12.5px;
      line-height: 1.75;
    }
    :host(.ok) { border-color: var(--sr-ok-border); background: var(--sr-ok-bg); color: var(--sr-note-ok-text); }
    :host(.warn) { border-color: var(--sr-warn-border); background: var(--sr-warn-bg); color: var(--sr-note-warn-text); }
    :host(.bad) { border-color: var(--sr-bad-border); background: var(--sr-bad-bg); color: var(--sr-note-bad-text); }
    :host(.info) { border-color: var(--sr-info-border); background: var(--sr-info-bg); color: var(--sr-note-info-text); }
    .icon {
      flex: 0 0 auto;
      margin-block-start: 2px;
      fill: none;
      stroke: var(--sr-neu);
      stroke-width: 2;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
    :host(.ok) .icon { stroke: var(--sr-ok); }
    :host(.warn) .icon { stroke: var(--sr-warn); }
    :host(.bad) .icon { stroke: var(--sr-bad); }
    :host(.info) .icon { stroke: var(--sr-info); }
    .text {
      min-inline-size: 0;
    }
    .text ::ng-deep b {
      color: var(--sr-text);
    }
  `,
  host: { '[class]': 'tone()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Note {
  readonly tone = input<NoteTone>('neu');
}
