import { Directionality } from '@angular/cdk/bidi';
import { ChangeDetectionStrategy, Component, ElementRef, inject, input, model } from '@angular/core';
import { rovingIndex } from '../roving';

/** One tab. `count` shows a small number next to the label (e.g. open invoices). */
export interface TabItem<T extends string = string> {
  id: T;
  label: string;
  count?: number | string;
}

let nextTabsId = 0;

/**
 * A row of tabs (`.tabs/.tab`). Only the tab list: the screen shows the selected panel and links
 * it with `panelId` / `tabId`. Arrow keys move and select, Home/End jump.
 *
 * ```html
 * <sr-tabs #tabs i18n-ariaLabel ariaLabel="ملف العميل" [tabs]="sections" [(selected)]="section" />
 * <section role="tabpanel" [id]="tabs.panelId(section())" [attr.aria-labelledby]="tabs.tabId(section())">…</section>
 * ```
 */
@Component({
  selector: 'sr-tabs',
  template: `
    @for (tab of tabs(); track tab.id; let i = $index) {
      <button
        type="button"
        role="tab"
        [id]="tabId(tab.id)"
        [attr.aria-selected]="tab.id === selected()"
        [attr.aria-controls]="panelId(tab.id)"
        [tabIndex]="tab.id === selected() ? 0 : -1"
        (click)="selected.set(tab.id)"
        (keydown)="onKey($event, i)"
      >
        {{ tab.label }}
        @if (tab.count !== undefined) {
          <span class="count">{{ tab.count }}</span>
        }
      </button>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      gap: 4px;
      padding: 0 16px;
      border-block-end: 1px solid var(--sr-surface-border);
    }
    button {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      block-size: 46px;
      padding: 0 12px;
      border: 0;
      border-block-end: 2px solid transparent;
      background: transparent;
      color: var(--sr-text-dim);
      font-weight: 600;
      font-size: var(--sr-fs-body);
      cursor: pointer;
    }
    button[aria-selected='true'] {
      border-block-end-color: var(--sr-gold);
      color: var(--sr-text);
      font-weight: 700;
    }
    .count {
      min-inline-size: 20px;
      padding: 0 6px;
      border-radius: var(--sr-radius-chip);
      background: var(--sr-nav-chip);
      font-size: 11.5px;
      line-height: 20px;
      text-align: center;
    }
  `,
  host: {
    role: 'tablist',
    '[attr.aria-label]': 'ariaLabel() || null',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Tabs<T extends string = string> {
  readonly tabs = input.required<readonly TabItem<T>[]>();
  readonly selected = model.required<T>();
  readonly ariaLabel = input('');

  private readonly prefix = `sr-tabs-${nextTabsId++}`;
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly dir = inject(Directionality);

  /** Id of a tab button (for the panel's `aria-labelledby`). */
  tabId(id: T): string {
    return `${this.prefix}-tab-${id}`;
  }

  /** Id the screen gives to a tab's panel. */
  panelId(id: T): string {
    return `${this.prefix}-panel-${id}`;
  }

  protected onKey(event: KeyboardEvent, index: number): void {
    const next = rovingIndex(event.key, index, this.tabs().length, this.dir.value === 'rtl');
    if (next === null) return;
    event.preventDefault();
    this.selected.set(this.tabs()[next].id);
    this.host.querySelectorAll('button')[next]?.focus();
  }
}
