import { CdkTrapFocus } from '@angular/cdk/a11y';
import { BreakpointObserver } from '@angular/cdk/layout';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { PreferenceStore } from '../../core/storage/preference-store';
import { Toasts } from '../../shared/ui/toast/toast';
import { Sidebar } from '../sidebar/sidebar';
import { TopCounts } from '../topbar/top-counts.service';
import { Topbar } from '../topbar/topbar';

/** Below this width the Sidebar becomes a drawer opened from the Topbar. */
const drawerQuery = '(max-width: 1024px)';
const collapsedKey = 'nav.collapsed';

/**
 * The frame around every signed-in page (FE-S2): Sidebar at the start side, Topbar, and the page.
 * On wide screens the Sidebar can collapse to icons (remembered); on tablets and phones it is a
 * drawer that traps focus, closes on Escape, on the backdrop and after navigating. Toasts (D54)
 * show at the bottom of every signed-in page.
 */
@Component({
  selector: 'sr-shell',
  imports: [RouterOutlet, Sidebar, Topbar, CdkTrapFocus, Toasts],
  providers: [TopCounts],
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown.escape)': 'drawerOpen.set(false)' },
})
export class Shell {
  private readonly store = inject(PreferenceStore);

  protected readonly drawerMode = toSignal(
    inject(BreakpointObserver)
      .observe(drawerQuery)
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );
  protected readonly drawerOpen = signal(false);
  protected readonly collapsed = signal(this.store.read(collapsedKey) === 'true');

  constructor() {
    inject(Router)
      .events.pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe(() => this.drawerOpen.set(false));
  }

  protected toggleCollapsed(): void {
    if (this.drawerMode()) {
      this.drawerOpen.set(false);
      return;
    }
    const collapsed = !this.collapsed();
    this.collapsed.set(collapsed);
    this.store.write(collapsedKey, String(collapsed));
  }
}
