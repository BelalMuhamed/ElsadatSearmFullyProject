import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from '../../shared/ui/button/button';
import { Card } from '../../shared/ui/card/card';
import { State } from '../../shared/ui/state/state';

/** The missing-page state, inside the shell (FE-S2). */
@Component({
  selector: 'sr-not-found-page',
  imports: [RouterLink, Button, Card, State],
  template: `
    <sr-card>
      <sr-state kind="notFound" level="1">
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
export class NotFoundPage {}
