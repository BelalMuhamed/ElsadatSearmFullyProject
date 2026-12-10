import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

/** One step of the path above a page's title. The last one is the page itself and has no link. */
export interface Crumb {
  readonly label: string;
  readonly link?: string;
}

/**
 * The top of a page (`.head`): the path, the title, a line under it, and the page's actions
 * (projected) on the end side. Without a `heading` it shows the path only (a page whose title sits
 * in its own card).
 *
 * ```html
 * <sr-page-header [crumbs]="crumbs" i18n-heading heading="المستخدمين" [sub]="summary()">
 *   <button srButton variant="primary">+ مستخدم جديد</button>
 * </sr-page-header>
 * ```
 */
@Component({
  selector: 'sr-page-header',
  imports: [RouterLink],
  template: `
    <div class="titles">
      @if (crumbs().length) {
        <nav class="crumbs" i18n-aria-label="@@crumbs.label" aria-label="المسار">
          <ol>
            @for (crumb of crumbs(); track $index; let last = $last) {
              <li>
                @if (crumb.link) {
                  <a [routerLink]="crumb.link">{{ crumb.label }}</a>
                } @else {
                  <span [attr.aria-current]="last ? 'page' : null">{{ crumb.label }}</span>
                }
              </li>
            }
          </ol>
        </nav>
      }
      @if (heading()) {
        <h1 class="h1">{{ heading() }}</h1>
      }
      @if (sub()) {
        <p class="sub">{{ sub() }}</p>
      }
    </div>
    <div class="actions"><ng-content /></div>
  `,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-end;
      justify-content: space-between;
      gap: 12px;
    }
    .titles {
      display: flex;
      flex-direction: column;
      min-inline-size: 0;
    }
    ol {
      display: flex;
      flex-wrap: wrap;
      margin: 0;
      padding: 0;
      list-style: none;
      color: var(--sr-text-muted);
      font-size: 12.5px;
    }
    li:not(:last-child)::after {
      content: '›';
      margin-inline: 6px;
    }
    a {
      color: inherit;
      text-decoration: none;
    }
    a:hover {
      color: var(--sr-text);
      text-decoration: underline;
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 10px;
    }
    .actions:empty {
      display: none;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PageHeader {
  readonly crumbs = input<readonly Crumb[]>([]);
  readonly heading = input('');
  readonly sub = input('');
}
