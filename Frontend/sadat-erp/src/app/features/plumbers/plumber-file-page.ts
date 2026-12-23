import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LoyaltyPermissions } from '../../core/permissions/permission-codes';
import { SrDatePipe, SrNumberPipe } from '../../shared/pipes/format.pipes';
import { initials } from '../../shared/text/initials';
import { Button, Card, Chip, Crumb, Note, PageHeader, Skeleton, State, TabItem, Tabs } from '../../shared/ui';
import { PointsHistory } from '../loyalty/points-history';
import { PlumberActions } from './plumber-actions';
import { PlumberDetails } from './plumbers.models';
import { PlumbersService } from './plumbers.service';

type FileTab = 'details' | 'points';

/** A whole number above zero from the URL, or null. */
function positive(value: string): number | null {
  const parsed = Number(value);
  return Number.isInteger(parsed) && parsed > 0 ? parsed : null;
}

/**
 * Screen 46 — the basic part of the plumber's file (M5-S6): the head with «اعمله حساب» (D162), «البيانات»
 * and «حركة النقاط» (`?tab=`). Inspections, coupons, gifts, stars and the two side cards come in M12 (D155).
 */
@Component({
  selector: 'sr-plumber-file-page',
  imports: [Button, Card, Chip, Note, PageHeader, PointsHistory, RouterLink, Skeleton, SrDatePipe, SrNumberPipe, State, Tabs],
  templateUrl: './plumber-file-page.html',
  styleUrl: './plumber-file-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PlumberFilePage {
  private readonly plumbers = inject(PlumbersService);
  private readonly actions = inject(PlumberActions);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap, { requireSync: true });

  /** The route's `:id`. */
  readonly id = input.required<string>();
  private readonly plumberId = computed(() => positive(this.id()));

  private readonly loaded = rxResource({
    // No request for an id that isn't one: the page says «not found» by itself.
    params: () => this.plumberId() ?? undefined,
    stream: ({ params }) => this.plumbers.get(params),
  });
  protected readonly plumber = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  protected readonly error = computed(() =>
    this.plumberId() === null
      ? new ApiError(404, 'Plumber.NotFound', $localize`:@@plumberFile.notFound:السبّاك ده مش موجود.`)
      : resourceError(this.loaded.error()),
  );

  protected readonly canUpdate = computed(() => this.auth.can(LoyaltyPermissions.plumbersUpdate));
  protected readonly canDeactivate = computed(() => this.auth.can(LoyaltyPermissions.plumbersDeactivate));

  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.loyalty:المعاينات والولاء` },
    { label: $localize`:@@nav.loyalty.plumbers:السبّاكين`, link: '/loyalty/plumbers' },
    { label: this.plumber()?.name ?? $localize`:@@route.plumberFile:ملف السبّاك` },
  ]);

  protected readonly tabs: readonly TabItem<FileTab>[] = [
    { id: 'details', label: $localize`:@@customerFile.details:البيانات` },
    { id: 'points', label: $localize`:@@points.title:حركة النقاط` },
  ];
  protected readonly tab = computed<FileTab>(() => (this.query().get('tab') === 'points' ? 'points' : 'details'));

  protected readonly initials = initials;

  protected openTab(tab: FileTab): void {
    void this.router.navigate([], { queryParams: { tab, page: null, reason: null }, queryParamsHandling: 'merge', replaceUrl: true });
  }

  protected edit(): Promise<void> {
    return this.change((plumber) => this.actions.edit(plumber.id));
  }

  protected createAccount(): Promise<void> {
    return this.change((plumber) => this.actions.createAccount(plumber.id, plumber.name));
  }

  protected setActive(active: boolean): Promise<void> {
    return this.change((plumber) => this.actions[active ? 'activate' : 'deactivate'](plumber.id, plumber.name, plumber.hasAccount));
  }

  protected reload(): void {
    this.loaded.reload();
  }

  private async change(action: (plumber: PlumberDetails) => Promise<boolean>): Promise<void> {
    const plumber = this.plumber();
    if (plumber && (await action(plumber))) {
      this.reload();
    }
  }
}
