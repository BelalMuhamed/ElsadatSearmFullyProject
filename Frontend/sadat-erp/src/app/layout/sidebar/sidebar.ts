import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { SrNumberPipe } from '../../shared/pipes/format.pipes';
import { initials } from '../../shared/text/initials';
import { TopCounts } from '../topbar/top-counts.service';
import { NavGroup, NavItem, navGroups, navUrl } from '../nav/nav-items';

/** A group as shown: only the items the user may open. */
interface VisibleGroup {
  readonly group: NavGroup;
  readonly url: string;
  readonly items: readonly { readonly item: NavItem; readonly url: string }[];
}

/**
 * The Sidebar (FE-S2, `Sidebar.dc.html`): 11 groups filtered by permission (D51), the current
 * group opens by itself and its current item is marked, other groups open on click. Collapsed, it
 * shows the group icons only. The user's name and sign-out sit at the bottom.
 */
@Component({
  selector: 'sr-sidebar',
  imports: [RouterLink, SrNumberPipe],
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Sidebar {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  /** The groups' numbers (`GET /api/me/badges`). */
  protected readonly counts = inject(TopCounts);

  /** Icons only (the user's choice, kept by the shell). */
  readonly collapsed = input(false);
  /** Asks the shell to collapse or expand. */
  readonly collapseToggled = output<void>();
  /** A link was followed (also the current page's), so the drawer can close. */
  readonly linkFollowed = output<void>();

  protected readonly user = this.auth.user;

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.router.url),
    ),
    { initialValue: this.router.url },
  );

  /** The path without query or fragment. */
  private readonly path = computed(() => this.url().split(/[?#]/)[0]);

  protected readonly groups = computed<readonly VisibleGroup[]>(() => {
    this.user(); // re-filter when the user (and so the permissions) changes
    return navGroups
      .map((group) => ({
        group,
        url: navUrl(group),
        items: group.items
          .filter((item) => this.auth.can(item.permission))
          .map((item) => ({ item, url: navUrl(group, item) })),
      }))
      .filter((visible) => visible.group.items.length === 0 || visible.items.length > 0);
  });

  /** Groups the user opened by hand; the current group is always open. */
  private readonly opened = signal<ReadonlySet<string>>(new Set());

  protected readonly initials = computed(() => initials(this.user()?.name));

  constructor() {
    // Moving to another group closes the ones opened by hand, like the mockup (one open group).
    effect(() => {
      this.path();
      this.opened.set(new Set());
    });
  }

  /** True for the group that holds the current page. */
  protected isCurrentGroup(visible: VisibleGroup): boolean {
    const path = this.path();
    return visible.group.path === '' ? path === '/' : path === visible.url || path.startsWith(visible.url + '/');
  }

  /** True for the item of the current page (longest match, so `invoices/new` beats `invoices`). */
  protected isCurrentItem(visible: VisibleGroup, url: string): boolean {
    const path = this.path();
    const matches = visible.items.filter((entry) => path === entry.url || path.startsWith(entry.url + '/'));
    const best = matches.sort((a, b) => b.url.length - a.url.length)[0];
    return best?.url === url;
  }

  protected isOpen(visible: VisibleGroup): boolean {
    return !this.collapsed() && (this.isCurrentGroup(visible) || this.opened().has(visible.group.path));
  }

  protected toggle(visible: VisibleGroup): void {
    if (this.collapsed()) {
      // Icons only: expand the Sidebar and show this group's items.
      this.collapseToggled.emit();
    }
    const opened = new Set(this.opened());
    if (opened.has(visible.group.path) && !this.collapsed()) {
      opened.delete(visible.group.path);
    } else {
      opened.add(visible.group.path);
    }
    this.opened.set(opened);
  }

  protected logout(): void {
    this.auth.logout().subscribe();
  }

  protected readonly collapseLabel = $localize`:@@sidebar.collapse:تصغير القائمة`;
  protected readonly expandLabel = $localize`:@@sidebar.expand:تكبير القائمة`;
  protected readonly allPermissions = $localize`:@@sidebar.allPermissions:كل الصلاحيات`;
}
