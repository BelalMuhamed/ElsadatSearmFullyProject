import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { LoyaltyPermissions } from '../../core/permissions/permission-codes';
import { ExportButton } from '../../shared/export';
import { createListQuery } from '../../shared/list/list-query';
import { openNewOnArrival } from '../../shared/list/open-new';
import { SrNumberPipe, formatNumber } from '../../shared/pipes/format.pipes';
import { countPlumbers } from '../../shared/text/counts';
import {
  Button,
  CellDef,
  Chip,
  Crumb,
  FilterBar,
  FilterOption,
  FilterSelect,
  MenuButton,
  MenuItem,
  Note,
  PageHeader,
  RowKey,
  Search,
  Table,
  TableColumn,
  TableHead,
  ToastService,
} from '../../shared/ui';
import { PlumberActions } from './plumber-actions';
import { MAX_ACCOUNTS, PlumberListItem } from './plumbers.models';
import { PlumbersService } from './plumbers.service';

type RowAction = 'edit' | 'account' | 'deactivate' | 'activate';

/** A picked plumber who didn't get a login. */
interface AccountFailure {
  readonly name: string;
  readonly message: string;
}

/**
 * The plumbers (M5-S6), not in the design: our list pattern. The search, filters and page live in the URL
 * (D58); a name opens the plumber's file (screen 46). Picked rows can be exported or given logins (D163).
 */
@Component({
  selector: 'sr-plumbers-page',
  imports: [Button, CellDef, Chip, ExportButton, FilterBar, FilterSelect, MenuButton, Note, PageHeader, RouterLink, Search, SrNumberPipe, Table, TableHead],
  templateUrl: './plumbers-page.html',
  styleUrl: './plumbers-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PlumbersPage {
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly service = inject(PlumbersService);
  private readonly actions = inject(PlumberActions);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  protected readonly list = createListQuery<PlumberListItem>({
    path: 'plumbers',
    filters: ['search', 'governorateId', 'cityId', 'hasAccount', 'isActive'],
  });

  protected readonly title = $localize`:@@nav.loyalty.plumbers:السبّاكين`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.loyalty:المعاينات والولاء` }, { label: this.title }];
  /** «١٩٥ سبّاك»: the ones the filters leave. */
  protected readonly summary = computed(() => {
    const total = this.list.total();
    return total === null ? '' : countPlumbers(this.language.intlLocale(), total);
  });

  protected readonly canCreate = computed(() => this.auth.can(LoyaltyPermissions.plumbersCreate));
  protected readonly canImport = computed(() => this.auth.can(LoyaltyPermissions.plumbersImport));
  protected readonly canExport = computed(() => this.auth.can(LoyaltyPermissions.plumbersExport));
  /** Editing, and making logins. */
  protected readonly canUpdate = computed(() => this.auth.can(LoyaltyPermissions.plumbersUpdate));
  private readonly canDeactivate = computed(() => this.auth.can(LoyaltyPermissions.plumbersDeactivate));

  // ---- Filters -------------------------------------------------------------------------------

  protected readonly statuses: readonly FilterOption[] = [
    { value: 'true', label: $localize`:@@users.active:نشط` },
    { value: 'false', label: $localize`:@@users.suspendedStatus:موقوف` },
  ];

  protected readonly accountOptions: readonly FilterOption[] = [
    { value: 'true', label: $localize`:@@plumbers.hasAccount:ليه حساب` },
    { value: 'false', label: $localize`:@@plumbers.noAccount:من غير حساب` },
  ];

  // Without the names the two filters aren't shown; the list works the same.
  private readonly regions = rxResource({ stream: () => this.service.regions() });
  private readonly regionList = computed(() => (this.regions.hasValue() ? this.regions.value() : []));
  protected readonly governorates = computed<readonly FilterOption[]>(() =>
    this.regionList().map((governorate) => ({ value: String(governorate.id), label: governorate.name })),
  );
  /** The picked governorate's cities. */
  protected readonly cities = computed<readonly FilterOption[]>(() => {
    const picked = this.regionList().find((governorate) => String(governorate.id) === this.list.filter('governorateId'));
    return picked?.cities.map((city) => ({ value: String(city.id), label: city.name })) ?? [];
  });

  /** Another governorate: the picked city isn't in it. */
  protected pickGovernorate(governorateId: string | null): void {
    void this.router.navigate([], {
      queryParams: { governorateId, cityId: null, page: null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  // ---- The table -----------------------------------------------------------------------------

  protected readonly picked = signal<readonly RowKey[]>([]);
  protected readonly rowName = (row: PlumberListItem) => row.name;
  protected readonly columns: readonly TableColumn<PlumberListItem>[] = [
    { key: 'name', header: $localize`:@@plumbers.name:السبّاك` },
    { key: 'phone', header: $localize`:@@customers.phone:الموبايل`, kind: 'code', width: '130px' },
    { key: 'specialty', header: $localize`:@@plumber.specialty:التخصص`, value: (row) => row.specialty ?? '—', width: '150px' },
    { key: 'city', header: $localize`:@@customers.city:المدينة`, value: (row) => row.cityName ?? '—', width: '130px' },
    { key: 'points', header: $localize`:@@products.points:النقاط`, kind: 'number', width: '90px' },
    { key: 'hasAccount', header: $localize`:@@plumbers.account:الحساب`, width: '120px' },
    { key: 'isActive', header: $localize`:@@users.status:الحالة`, width: '100px' },
    { key: 'actions', header: $localize`:@@users.actions:إجراءات`, hideHeader: true, exportable: false, width: '70px' },
  ];
  /** The file also has the licence, the governorate and the address, which the table leaves out. */
  protected readonly exportColumns: readonly TableColumn<never>[] = [
    ...this.columns.slice(0, 3),
    { key: 'licenseNumber', header: $localize`:@@plumber.license:رقم الرخصة` },
    { key: 'governorate', header: $localize`:@@customers.governorate:المحافظة` },
    this.columns[3],
    { key: 'address', header: $localize`:@@customers.address:العنوان` },
    ...this.columns.slice(4, -1),
  ];

  /** What the user may do on a row; none = no «⋯». */
  protected rowActions(row: PlumberListItem): readonly MenuItem<RowAction>[] {
    const change: MenuItem<RowAction> = row.isActive
      ? { id: 'deactivate', label: $localize`:@@plumbers.deactivate:أوقف السبّاك`, danger: true }
      : { id: 'activate', label: $localize`:@@plumbers.activate:رجّع السبّاك` };
    return [
      ...(this.canUpdate() ? [{ id: 'edit' as const, label: $localize`:@@regions.edit:تعديل` }] : []),
      ...(this.canUpdate() && !row.hasAccount && row.isActive
        ? [{ id: 'account' as const, label: $localize`:@@plumbers.createAccount:اعمله حساب` }]
        : []),
      ...(this.canDeactivate() ? [change] : []),
    ];
  }

  constructor() {
    openNewOnArrival(() => this.addThenOpen());
  }

  protected async add(): Promise<void> {
    if ((await this.actions.add()) !== null) {
      this.list.reload();
    }
  }

  /** From «+ مستخدم جديد»: on to the new plumber's file, where the login is made (D162). */
  private async addThenOpen(): Promise<void> {
    const id = this.canCreate() ? await this.actions.add() : null;
    if (id !== null) {
      await this.router.navigate(['/loyalty/plumbers', id]);
    }
  }

  protected async run(action: RowAction, row: PlumberListItem): Promise<void> {
    const actions: Record<RowAction, () => Promise<boolean>> = {
      edit: () => this.actions.edit(row.id),
      account: () => this.actions.createAccount(row.id, row.name),
      deactivate: () => this.actions.deactivate(row.id, row.name, row.hasAccount),
      activate: () => this.actions.activate(row.id, row.name, row.hasAccount),
    };
    if (await actions[action]()) {
      this.list.reload();
    }
  }

  // ---- Logins for the picked plumbers (D163) ---------------------------------------------------

  protected readonly pickedLabel = computed(() =>
    $localize`:@@plumbers.picked:متحدد ${countPlumbers(this.language.intlLocale(), this.picked().length)}:count:`,
  );
  protected readonly accountsLock = computed(() =>
    this.picked().length > MAX_ACCOUNTS
      ? $localize`:@@plumbers.tooMany:${formatNumber(this.language.intlLocale(), MAX_ACCOUNTS, 0)}:max: سبّاك بالكتير في المرة`
      : '',
  );
  protected readonly makingAccounts = signal(false);
  protected readonly failures = signal<readonly AccountFailure[]>([]);

  protected async createAccounts(): Promise<void> {
    this.failures.set([]);
    this.makingAccounts.set(true);
    try {
      const results = await this.actions.createAccounts(this.picked().map(Number));
      if (!results) {
        return;
      }
      const created = results.filter((result) => result.succeeded).length;
      this.failures.set(
        results.filter((result) => !result.succeeded).map((result) => ({ name: result.name ?? `#${result.id}`, message: result.message ?? '' })),
      );
      if (created > 0) {
        this.toast.success($localize`:@@plumbers.accountsCreated:اتعملت حسابات لـ ${countPlumbers(this.language.intlLocale(), created)}:count:.`);
      }
      this.picked.set([]);
      this.list.reload();
    } finally {
      this.makingAccounts.set(false);
    }
  }
}
