import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * One entry of the legend over a permission grid: the cell's look and what it means.
 *
 * ```html
 * <sr-matrix-key state="Granted">متضافة ليه هو</sr-matrix-key>
 * ```
 */
@Component({
  selector: 'sr-matrix-key',
  template: `<i [class]="state()" aria-hidden="true">{{ state() === 'Granted' ? '+' : '✓' }}</i><span><ng-content /></span>`,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 6px;
    }
    i {
      display: grid;
      place-items: center;
      inline-size: 22px;
      block-size: 20px;
      border-radius: 6px;
      font: 700 13px var(--sr-font);
    }
    .Category {
      background: var(--sr-cell-cat-bg);
      color: var(--sr-cell-cat-text);
    }
    .Granted {
      background: var(--sr-cell-add-bg);
      color: var(--sr-cell-add-text);
    }
    .Revoked {
      background: var(--sr-cell-rm-bg);
      color: var(--sr-cell-rm-text);
      text-decoration: line-through 2px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MatrixKey {
  readonly state = input.required<'Category' | 'Granted' | 'Revoked'>();
}
