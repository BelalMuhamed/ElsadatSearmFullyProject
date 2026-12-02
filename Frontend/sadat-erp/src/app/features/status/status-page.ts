import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from '../../shared/ui/button/button';
import { Card } from '../../shared/ui/card/card';
import { State } from '../../shared/ui/state/state';

/** Which state the page explains. */
export type StatusKind = 'forbidden' | 'notFound';

/**
 * Screen 14's «ممنوع» state and the missing-page state, inside the shell (FE-S2, on `sr-state`
 * since FE-S3). `kind` comes from the route data; `page` (query) names the page the user tried to
 * open. Asking for the permission from here (an approval request) comes with M1's permission
 * categories.
 */
@Component({
  selector: 'sr-status-page',
  imports: [RouterLink, Button, Card, State],
  template: `
    <sr-card>
      <sr-state [kind]="kind()" [page]="page()" level="1">
        <a srButton routerLink="/" i18n="@@status.home">رجوع للرئيسية</a>
      </sr-state>
    </sr-card>
  `,
  styles: `
    :host {
      display: grid;
      place-items: center;
      min-block-size: 60vh;
    }
    sr-card {
      max-inline-size: 520px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusPage {
  readonly kind = input<StatusKind>('notFound');
  /** The page the user tried to open (forbidden only). */
  readonly page = input<string>('');
}
