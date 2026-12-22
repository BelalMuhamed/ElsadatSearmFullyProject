import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiClient } from '../../core/api/api-client';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { SalesPermissions } from '../../core/permissions/permission-codes';
import { SrDatePipe, SrNumberPipe, SrWhenPipe, formatNumber } from '../../shared/pipes/format.pipes';
import { initials } from '../../shared/text/initials';
import { Button, Card, Chip, Crumb, Note, PageHeader, Skeleton, State, TabItem, Tabs } from '../../shared/ui';
import { PartyStatement } from '../accounts/party-statement';
import { PointsHistory } from '../loyalty/points-history';
import { PointsHistoryPage } from '../loyalty/points.models';
import { CustomerActions } from './customer-actions';
import { CustomerBalance } from './customer-balance';
import { CustomerDiscount, customerTypeNames } from './customers.models';
import { CustomersService } from './customers.service';

type FileTab = 'statement' | 'points' | 'details';

/** A whole number above zero from the URL, or null. */
function positive(value: string): number | null {
  const parsed = Number(value);
  return Number.isInteger(parsed) && parsed > 0 ? parsed : null;
}

/**
 * Screen 27 — the customer's file (M5-S4): the head, then «كشف الحساب», «حركة النقاط» and «البيانات»
 * (`?tab=`). Without `Sales.Customers.ViewBalance` there is no balance and no statement, and it opens
 * on the points. Invoices, returns, the debt's age and the head's money buttons come with their
 * modules (D155).
 */
@Component({
  selector: 'sr-customer-file-page',
  imports: [
    Button,
    Card,
    Chip,
    CustomerBalance,
    Note,
    PageHeader,
    PartyStatement,
    PointsHistory,
    RouterLink,
    Skeleton,
    SrDatePipe,
    SrNumberPipe,
    SrWhenPipe,
    State,
    Tabs,
  ],
  templateUrl: './customer-file-page.html',
  styleUrl: './customer-file-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomerFilePage {
  private readonly api = inject(ApiClient);
  private readonly customers = inject(CustomersService);
  private readonly actions = inject(CustomerActions);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap, { requireSync: true });

  /** The route's `:id`. */
  readonly id = input.required<string>();
  private readonly customerId = computed(() => positive(this.id()));

  private readonly loaded = rxResource({
    // No request for an id that isn't one: the page says «not found» by itself.
    params: () => this.customerId() ?? undefined,
    stream: ({ params }) => this.customers.get(params),
  });
  protected readonly customer = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  protected readonly error = computed(() =>
    this.customerId() === null
      ? new ApiError(404, 'Customer.NotFound', $localize`:@@customerFile.notFound:العميل ده مش موجود.`)
      : resourceError(this.loaded.error()),
  );

  // The server answers the current month; the card isn't there when it fails.
  private readonly monthPoints = rxResource({
    params: () => this.customer()?.id,
    stream: ({ params }) => this.api.get<PointsHistoryPage>(`customers/${params}/points`, { pageSize: 1 }),
  });
  protected readonly invoicePoints = computed(() => {
    if (!this.monthPoints.hasValue()) {
      return null;
    }
    const points = this.monthPoints.value().fromInvoices;
    const amount = formatNumber(this.language.intlLocale(), Math.abs(points), 0);
    return points === 0 ? amount : `${points > 0 ? '+' : '−'}${amount}`;
  });

  protected readonly canUpdate = computed(() => this.auth.can(SalesPermissions.customersUpdate));
  protected readonly canSuspend = computed(() => this.auth.can(SalesPermissions.customersDeactivate));
  protected readonly canExport = computed(() => this.auth.can(SalesPermissions.customersExport));
  private readonly canSeeBalance = computed(() => this.auth.can(SalesPermissions.customersViewBalance));

  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.sales:المبيعات` },
    { label: $localize`:@@nav.sales.customers:العملاء`, link: '/sales/customers' },
    { label: this.customer()?.name ?? $localize`:@@route.customerFile:ملف العميل` },
  ]);

  protected readonly tabs = computed<readonly TabItem<FileTab>[]>(() => [
    ...(this.canSeeBalance() ? [{ id: 'statement' as const, label: $localize`:@@route.accountStatement:كشف حساب` }] : []),
    { id: 'points', label: $localize`:@@points.title:حركة النقاط` },
    { id: 'details', label: $localize`:@@customerFile.details:البيانات` },
  ]);
  /** The URL's tab when the user has it, else the first. */
  protected readonly tab = computed<FileTab>(() => {
    const tabs = this.tabs();
    return (tabs.find((tab) => tab.id === this.query().get('tab')) ?? tabs[0]).id;
  });

  protected readonly typeNames = customerTypeNames;
  protected readonly initials = initials;

  /** «خصمه ٥٪ + ٣٪», the ones that take something off; '' when none does. */
  protected readonly discountText = computed(() => {
    const percents = (this.customer()?.discounts ?? []).filter((discount) => discount.effective > 0).map((discount) => this.percent(discount.effective));
    return percents.length ? $localize`:@@customerFile.discounts:خصمه ${percents.join(' + ')}:percents:` : '';
  });

  /** «٥٪ خاص بيه», «٣٪ من الخصم العام». */
  protected discountLine(discount: CustomerDiscount): string {
    const percent = this.percent(discount.effective);
    return discount.special === null
      ? $localize`:@@customerFile.generalDiscount:${percent}:percent: من الخصم العام`
      : $localize`:@@customerFile.ownDiscount:${percent}:percent: خاص بيه`;
  }

  private percent(value: number): string {
    return $localize`:@@customerFile.percent:${formatNumber(this.language.intlLocale(), value)}:value:٪`;
  }

  /** Another tab keeps the days; the page and the reason belong to the one left. */
  protected openTab(tab: FileTab): void {
    void this.router.navigate([], { queryParams: { tab, page: null, reason: null }, queryParamsHandling: 'merge', replaceUrl: true });
  }

  protected async edit(): Promise<void> {
    const customer = this.customer();
    if (customer && (await this.actions.edit(customer.id))) {
      this.reload();
    }
  }

  protected async setActive(active: boolean): Promise<void> {
    const customer = this.customer();
    if (customer && (await this.actions[active ? 'reactivate' : 'suspend'](customer.id, customer.name))) {
      this.reload();
    }
  }

  protected reload(): void {
    this.loaded.reload();
  }
}
