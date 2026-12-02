import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { State } from '../../shared/ui/state/state';

/**
 * Stands in for a screen whose module isn't built yet (FE-S2): every Sidebar item already has its
 * route, and this page tells the user the screen is on its way. `label` comes from the route data.
 */
@Component({
  selector: 'sr-coming-soon-page',
  imports: [State],
  template: `<sr-state kind="empty" level="1" [heading]="label()" [message]="text" />`,
  styles: `
    :host {
      display: grid;
      place-items: center;
      min-block-size: 60vh;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ComingSoonPage {
  /** The screen's name, from the route data. */
  readonly label = input<string>('');

  protected readonly text = $localize`:@@comingSoon.text:الشاشة دي لسه بتتبني.`;
}
