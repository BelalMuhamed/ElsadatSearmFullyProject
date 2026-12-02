import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

/** Which state the page explains. */
export type StatusKind = 'forbidden' | 'notFound';

/**
 * Screen 14's «ممنوع» state and the missing-page state, inside the shell (FE-S2). `kind` comes from
 * the route data; `page` (query) names the page the user tried to open. Asking for the permission
 * from here (an approval request) comes with M1's permission categories.
 */
@Component({
  selector: 'sr-status-page',
  imports: [RouterLink],
  template: `
    <section class="box" [class.forbidden]="kind() === 'forbidden'">
      <span class="badge" aria-hidden="true">
        @if (kind() === 'forbidden') {
          <svg width="26" height="26" viewBox="0 0 24 24"><path d="M6 11V8a6 6 0 1 1 12 0v3M5 11h14v10H5zM12 15v2" /></svg>
        } @else {
          <svg width="26" height="26" viewBox="0 0 24 24"><path d="M11 4a7 7 0 1 1 0 14 7 7 0 0 1 0-14zM20 20l-3.5-3.5M8.5 11h5" /></svg>
        }
      </span>
      @if (kind() === 'forbidden') {
        @if (page()) {
          <h1 i18n="@@status.forbiddenPageTitle">الصفحة دي محتاجة صلاحية «{{ page() }}»</h1>
        } @else {
          <h1 i18n="@@status.forbiddenTitle">الصفحة دي محتاجة صلاحية</h1>
        }
        <p i18n="@@status.forbiddenText">مش معاك الصلاحية دي. لو محتاجها في شغلك، كلّم مسؤول النظام في شركتك.</p>
      } @else {
        <h1 i18n="@@status.notFoundTitle">الصفحة دي مش موجودة</h1>
        <p i18n="@@status.notFoundText">يمكن اللينك اتكتب غلط أو الصفحة اتنقلت. ابدأ من الرئيسية أو من القائمة.</p>
      }
      <a class="home" routerLink="/" i18n="@@status.home">رجوع للرئيسية</a>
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
      gap: 12px;
      max-inline-size: 480px;
      padding: 36px 32px;
      border-radius: var(--sr-radius-card);
      background: var(--sr-surface);
      border: 1px solid var(--sr-surface-border);
      box-shadow: var(--sr-surface-shadow);
      text-align: center;
    }
    .badge {
      display: grid;
      place-items: center;
      inline-size: 56px;
      block-size: 56px;
      border-radius: 16px;
      background: var(--sr-neu-bg);
      border: 1px solid var(--sr-neu-border);
      color: var(--sr-neu);
    }
    .forbidden .badge {
      background: var(--sr-bad-bg);
      border-color: var(--sr-bad-border);
      color: var(--sr-bad);
    }
    svg {
      fill: none;
      stroke: currentColor;
      stroke-width: 1.8;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
    h1 {
      margin: 0;
      font-size: var(--sr-fs-h1);
      line-height: 1.5;
    }
    p {
      margin: 0;
      line-height: 1.8;
      color: var(--sr-text-dim);
    }
    .home {
      margin-block-start: 6px;
      padding: 10px 20px;
      border-radius: var(--sr-radius-control);
      border: 1px solid var(--sr-control-border);
      background: var(--sr-control-bg);
      color: var(--sr-text);
      font-weight: 600;
      text-decoration: none;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusPage {
  readonly kind = input<StatusKind>('notFound');
  /** The page the user tried to open (forbidden only). */
  readonly page = input<string>('');
}
