import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * Stands in for a screen whose module isn't built yet (FE-S2): every Sidebar item already has its
 * route, and this page tells the user the screen is on its way. `label` comes from the route data.
 */
@Component({
  selector: 'sr-coming-soon-page',
  template: `
    <section class="box">
      <svg width="40" height="40" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
        <path d="M14.7 6.3a4 4 0 0 0-5.4 5.4L3 18l3 3 6.3-6.3a4 4 0 0 0 5.4-5.4l-2.5 2.5-2.4-.6-.6-2.4z" />
      </svg>
      @if (label()) {
        <h1>{{ label() }}</h1>
      }
      <p i18n="@@comingSoon.text">الشاشة دي لسه بتتبني.</p>
    </section>
  `,
  styles: `
    :host {
      display: grid;
      place-items: center;
      min-block-size: 60vh;
    }
    .box {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 10px;
      color: var(--sr-text-dim);
      text-align: center;
    }
    svg {
      color: var(--sr-gold);
    }
    h1 {
      margin: 0;
      font-size: var(--sr-fs-h1);
      color: var(--sr-text);
    }
    p {
      margin: 0;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ComingSoonPage {
  /** The screen's name, from the route data. */
  readonly label = input<string>('');
}
