import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { PurchasesPermissions } from '../../core/permissions/permission-codes';
import { SrDatePipe, SrMoneyPipe } from '../../shared/pipes/format.pipes';
import { initials } from '../../shared/text/initials';
import { Button, Card, Chip, Crumb, Note, PageHeader, Skeleton, State, TabItem, Tabs } from '../../shared/ui';
import { PartyStatement } from '../accounts/party-statement';
import { SupplierActions } from './supplier-actions';
import { SuppliersService } from './suppliers.service';

type FileTab = 'statement' | 'details';

/** A whole number above zero from the URL, or null. */
function positive(value: string): number | null {
  const parsed = Number(value);
  return Number.isInteger(parsed) && parsed > 0 ? parsed : null;
}

/**
 * Screen 29 — the supplier's file (M5-S5): the head, then «كشف الحساب» and «البيانات» (`?tab=`).
 * Without `Purchases.Suppliers.ViewBalance` there is no balance and no statement. Purchase invoices,
 * returns, payment vouchers and what they supply come with their modules (D155).
 */
@Component({
  selector: 'sr-supplier-file-page',
  imports: [
    Button,
    Card,
    Chip,
    Note,
    PageHeader,
    PartyStatement,
    RouterLink,
    Skeleton,
    SrDatePipe,
    SrMoneyPipe,
    State,
    Tabs,
  ],
  templateUrl: './supplier-file-page.html',
  styleUrl: './supplier-file-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SupplierFilePage {
  private readonly suppliers = inject(SuppliersService);
  private readonly actions = inject(SupplierActions);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap, { requireSync: true });

  /** The route's `:id`. */
  readonly id = input.required<string>();
  private readonly supplierId = computed(() => positive(this.id()));

  private readonly loaded = rxResource({
    // No request for an id that isn't one: the page says «not found» by itself.
    params: () => this.supplierId() ?? undefined,
    stream: ({ params }) => this.suppliers.get(params),
  });
  protected readonly supplier = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  protected readonly error = computed(() =>
    this.supplierId() === null
      ? new ApiError(404, 'Supplier.NotFound', $localize`:@@supplierFile.notFound:المورد ده مش موجود.`)
      : resourceError(this.loaded.error()),
  );

  protected readonly canUpdate = computed(() => this.auth.can(PurchasesPermissions.suppliersUpdate));
  protected readonly canDeactivate = computed(() => this.auth.can(PurchasesPermissions.suppliersDeactivate));
  protected readonly canExport = computed(() => this.auth.can(PurchasesPermissions.suppliersExport));
  private readonly canSeeBalance = computed(() => this.auth.can(PurchasesPermissions.suppliersViewBalance));

  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.purchases:المشتريات` },
    { label: $localize`:@@nav.purchases.suppliers:الموردين`, link: '/purchases/suppliers' },
    { label: this.supplier()?.name ?? $localize`:@@route.supplierFile:ملف المورد` },
  ]);

  protected readonly tabs = computed<readonly TabItem<FileTab>[]>(() => [
    ...(this.canSeeBalance() ? [{ id: 'statement' as const, label: $localize`:@@route.accountStatement:كشف حساب` }] : []),
    { id: 'details', label: $localize`:@@customerFile.details:البيانات` },
  ]);
  /** The URL's tab when the user has it, else the first. */
  protected readonly tab = computed<FileTab>(() => {
    const tabs = this.tabs();
    return (tabs.find((tab) => tab.id === this.query().get('tab')) ?? tabs[0]).id;
  });

  protected readonly initials = initials;
  /** The head's label says whose it is, so the amount has no sign. */
  protected readonly amount = Math.abs;

  /** Another tab keeps the days; the page belongs to the one left. */
  protected openTab(tab: FileTab): void {
    void this.router.navigate([], { queryParams: { tab, page: null }, queryParamsHandling: 'merge', replaceUrl: true });
  }

  protected async edit(): Promise<void> {
    const supplier = this.supplier();
    if (supplier && (await this.actions.edit(supplier.id))) {
      this.reload();
    }
  }

  protected async setActive(active: boolean): Promise<void> {
    const supplier = this.supplier();
    if (supplier && (await this.actions[active ? 'activate' : 'deactivate'](supplier.id, supplier.name))) {
      this.reload();
    }
  }

  protected reload(): void {
    this.loaded.reload();
  }
}
