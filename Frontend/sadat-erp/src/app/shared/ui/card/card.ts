import { ChangeDetectionStrategy, Component, booleanAttribute, input } from '@angular/core';

/**
 * The surface every block of content sits on (`.card`, `.card.hi`, `.pad`).
 * With a `heading`, a header row shows it on the start side and whatever is marked `srCardActions`
 * on the end side.
 *
 * ```html
 * <sr-card heading="العميل والخصومات">
 *   <button srCardActions srButton size="sm">غيّر</button>
 *   …
 * </sr-card>
 * ```
 */
@Component({
  selector: 'sr-card',
  template: `
    @if (heading()) {
      <header>
        <h2 class="h2">{{ heading() }}</h2>
        <ng-content select="[srCardActions]" />
      </header>
    }
    <ng-content />
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 14px;
      min-inline-size: 0;
      padding: 18px 20px;
      border-radius: var(--sr-radius-card);
      border: 1px solid var(--sr-surface-border);
      background: var(--sr-surface);
      box-shadow: var(--sr-surface-shadow);
    }
    :host(.flush) {
      padding: 0;
      overflow: hidden;
    }
    :host(.highlight) {
      border-color: var(--sr-surface-hi-border);
      background: var(--sr-surface-hi);
    }
    header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      flex-wrap: wrap;
    }
    /* Its own header only: a card inside it keeps its padding. */
    :host(.flush) > header {
      padding: 16px 20px 6px;
    }
  `,
  host: {
    '[class.highlight]': 'highlight()',
    '[class.flush]': 'flush()',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Card {
  /** Card title (H2). */
  readonly heading = input('');
  /** The gold-edged card that draws the eye (one per screen at most). */
  readonly highlight = input(false, { transform: booleanAttribute });
  /** No inner padding, content clipped to the corners (for tables). */
  readonly flush = input(false, { transform: booleanAttribute });
}
