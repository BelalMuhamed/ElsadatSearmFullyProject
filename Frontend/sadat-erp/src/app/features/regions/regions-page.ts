import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, ElementRef, Injector, afterNextRender, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { form, submit } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Observable, firstValueFrom } from 'rxjs';
import { saveFile } from '../../core/api/api-client';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AdminPermissions } from '../../core/permissions/permission-codes';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { NamesForm, namesSchema, toNames, toNamesForm } from '../../shared/forms/names';
import { HasUnsavedChanges } from '../../shared/forms/unsaved-changes';
import { SrNumberPipe } from '../../shared/pipes/format.pipes';
import { countCities } from '../../shared/text/counts';
import {
  Button,
  CellDef,
  Chip,
  ConfirmService,
  Crumb,
  InputControl,
  MenuButton,
  MenuItem,
  ModalService,
  PageHeader,
  Skeleton,
  State,
  Table,
  TableColumn,
  TableHead,
  TableNote,
  ToastService,
} from '../../shared/ui';
import { GovernorateModal, GovernorateModalData } from './governorate-modal';
import { City, Governorate, RegionErrors } from './regions.models';
import { RegionsService } from './regions.service';

type HeaderAction = 'import' | 'template';
type RowAction = 'stop' | 'restart' | 'delete';

/** The id of the row being added at the end of the table. */
const NEW_ROW = -1;

/**
 * Screen 76 — the regions (M2-S3): the governorates on the side, the chosen one's cities in a
 * table (`?id=` in the URL). A city is added and renamed in its own row; a governorate in a small
 * modal. A city with customers, sales reps or suppliers can only be stopped.
 */
@Component({
  selector: 'sr-regions-page',
  imports: [Button, CellDef, Chip, InputControl, MenuButton, PageHeader, RouterLink, Skeleton, SrNumberPipe, State, Table, TableHead, TableNote],
  templateUrl: './regions-page.html',
  styleUrl: './regions-page.scss',
  host: { '(window:beforeunload)': 'warnOnClose($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RegionsPage implements HasUnsavedChanges {
  private readonly regions = inject(RegionsService);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly confirm = inject(ConfirmService);
  private readonly modal = inject(ModalService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly document = inject(DOCUMENT);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  /** The chosen governorate, from the URL's query. */
  readonly id = input<string>();

  protected readonly title = $localize`:@@nav.admin.regions:المناطق`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.admin:الإدارة` }, { label: this.title }];

  // ---- What is on the server -----------------------------------------------------------------

  protected readonly listed = rxResource({ stream: () => this.regions.list() });
  protected readonly listError = computed(() => resourceError(this.listed.error()));
  protected readonly list = computed(() => (this.listed.hasValue() ? this.listed.value() : null));

  /** The one in the URL, or the first. */
  protected readonly chosen = computed<Governorate | null>(() => {
    const list = this.list() ?? [];
    return list.find((item) => String(item.id) === this.id()) ?? list[0] ?? null;
  });

  // ---- What I may do -------------------------------------------------------------------------

  protected readonly canCreate = computed(() => this.auth.can(AdminPermissions.regionsCreate));
  protected readonly canUpdate = computed(() => this.auth.can(AdminPermissions.regionsUpdate));
  private readonly canDelete = computed(() => this.auth.can(AdminPermissions.regionsDelete));

  protected readonly importItems: readonly MenuItem<HeaderAction>[] = [
    { id: 'import', label: $localize`:@@regions.importFile:ارفع ملف مدن` },
    { id: 'template', label: $localize`:@@import.template:حمّل نموذج الملف` },
  ];

  // ---- The city being added or renamed -------------------------------------------------------

  /** The city in edit (`NEW_ROW` for a new one); another governorate ends it. */
  protected readonly editing = linkedSignal<number | null, number | null>({ source: () => this.chosen()?.id ?? null, computation: () => null });
  private readonly cityModel = signal(toNamesForm());
  /** The names when the edit started, to tell whether anything was typed. */
  private readonly cityStart = signal(toNamesForm());
  /** A new form per edit: a server error («name taken») left from the last edit must not stay. */
  protected readonly cityForm = signal(this.newCityForm());
  protected readonly cityError = signal('');
  protected readonly errorOf = errorOf;
  protected readonly saveFirstText = $localize`:@@regions.saveFirst:احفظ المدينة اللي بتعدّلها الأول`;
  protected readonly addCityHint = $localize`:@@regions.noCitiesHint:ضيف مدينة من «+ مدينة»، أو ارفع ملف من «استيراد».`;

  protected readonly rows = computed<readonly City[]>(() => {
    const cities = this.chosen()?.cities ?? [];
    return this.editing() === NEW_ROW ? [...cities, blankCity] : cities;
  });
  protected readonly rowKey = (city: City) => city.id;
  protected readonly rowTone = (city: City) => (city.id === this.editing() ? ('sel' as const) : ('' as const));

  protected readonly columns: readonly TableColumn<City>[] = [
    { key: 'nameAr', header: $localize`:@@regions.colAr:بالعربي` },
    { key: 'nameEn', header: $localize`:@@regions.colEn:بالإنجليزي` },
    { key: 'customers', header: $localize`:@@regions.customers:عملاء`, kind: 'number', width: '80px' },
    { key: 'representatives', header: $localize`:@@regions.reps:مناديب`, kind: 'number', width: '80px' },
    { key: 'actions', header: $localize`:@@regions.actions:إجراءات`, hideHeader: true, width: '180px' },
  ];

  /** The name in the other language, under the main one; none when there is only the Arabic one. */
  protected otherName(governorate: Governorate): string | null {
    return this.language.language === 'ar' ? governorate.nameEn : governorate.nameEn ? governorate.nameAr : null;
  }

  protected citiesOf(governorate: Governorate): string {
    return countCities(this.language.intlLocale(), governorate.cities.length);
  }

  /** The governorate's «⋯»: stop or restart, and delete while it has no cities. */
  protected governorateActions(governorate: Governorate): readonly MenuItem<RowAction>[] {
    return this.actions(governorate.isActive, () =>
      governorate.cities.length ? $localize`:@@regions.hasCities:تحتها مدن. امسح مدنها الأول أو وقّف المحافظة.` : '',
    );
  }

  /** A city's «⋯». */
  protected cityActions(city: City): readonly MenuItem<RowAction>[] {
    return this.actions(city.isActive, () =>
      city.canDelete ? '' : $localize`:@@regions.cityInUse:عليها عملاء أو مناديب أو موردين. وقّفها بدل ما تمسحها.`,
    );
  }


  private actions(active: boolean, deleteLock: () => string): readonly MenuItem<RowAction>[] {
    return [
      ...(this.canUpdate()
        ? [
            active
              ? { id: 'stop' as const, label: $localize`:@@regions.stop:وقّف` }
              : { id: 'restart' as const, label: $localize`:@@regions.restart:رجّع` },
          ]
        : []),
      ...(this.canDelete() ? [{ id: 'delete' as const, label: $localize`:@@regions.delete:امسح`, danger: true, disabledReason: deleteLock() }] : []),
    ];
  }

  hasUnsavedChanges(): boolean {
    const typed = this.cityModel();
    const start = this.cityStart();
    return this.editing() !== null && (typed.nameAr !== start.nameAr || typed.nameEn !== start.nameEn);
  }

  /** The browser's own question before closing the tab. */
  protected warnOnClose(event: BeforeUnloadEvent): void {
    if (this.hasUnsavedChanges() && this.auth.user()) {
      event.preventDefault();
    }
  }

  protected reload(): void {
    this.listed.reload();
  }

  // ---- Header ----------------------------------------------------------------------------------

  protected runImport(action: HeaderAction): void {
    if (action === 'import') {
      void this.router.navigate(['/admin/regions/import']);
      return;
    }
    this.regions.importTemplate().subscribe({
      next: (file) => saveFile(file, this.document),
      error: (error: unknown) => this.failed(error),
    });
  }

  // ---- Governorates ----------------------------------------------------------------------------

  protected async editGovernorate(governorate?: Governorate): Promise<void> {
    const data: GovernorateModalData = { governorate };
    const id = await firstValueFrom(this.modal.open<number, GovernorateModalData>(GovernorateModal, { data }).closed);
    if (id === undefined) {
      return;
    }
    this.toast.success($localize`:@@regions.governorateSaved:المحافظة اتحفظت.`);
    this.listed.reload();
    if (!governorate) {
      await this.router.navigate([], { queryParams: { id }, replaceUrl: true });
    }
  }

  protected async runOnGovernorate(action: RowAction, governorate: Governorate): Promise<void> {
    const name = governorate.name;
    if (action === 'delete') {
      const sure = await this.confirm.ask({
        title: $localize`:@@regions.deleteGovernorateTitle:تمسح محافظة «${name}:name:»؟`,
        message: $localize`:@@regions.deleteText:مش هينفع ترجّعها.`,
        confirmLabel: $localize`:@@regions.delete:امسح`,
        danger: true,
      });
      if (sure && (await this.change(this.regions.removeGovernorate(governorate.id)))) {
        this.toast.success($localize`:@@regions.governorateDeleted:محافظة «${name}:name:» اتمسحت.`);
        await this.router.navigate([], { queryParams: { id: null }, replaceUrl: true });
      }
      return;
    }
    const stop = action === 'stop';
    if (
      stop &&
      !(await this.confirm.ask({
        title: $localize`:@@regions.stopGovernorateTitle:توقف محافظة «${name}:name:»؟`,
        message: $localize`:@@regions.stopGovernorateText:مدنها مش هتظهر في الاختيارات الجديدة. العملاء والمناديب اللي عليها يفضلوا زي ما هم، وتقدر ترجّعها في أي وقت.`,
        confirmLabel: $localize`:@@regions.stop:وقّف`,
      }))
    ) {
      return;
    }
    if (await this.change(this.regions.setGovernorateActive(governorate.id, !stop))) {
      this.toast.success(
        stop ? $localize`:@@regions.governorateStopped:محافظة «${name}:name:» اتوقفت.` : $localize`:@@regions.governorateRestarted:محافظة «${name}:name:» رجعت.`,
      );
    }
  }

  // ---- Cities ----------------------------------------------------------------------------------

  protected startCity(city?: City): void {
    this.cityStart.set(toNamesForm(city));
    this.cityModel.set(toNamesForm(city));
    this.cityForm.set(this.newCityForm());
    this.cityError.set('');
    this.editing.set(city?.id ?? NEW_ROW);
    afterNextRender(() => this.host.nativeElement.querySelector<HTMLInputElement>('tr.sel input')?.focus(), { injector: this.injector });
  }

  private newCityForm() {
    return form(this.cityModel, namesSchema, { injector: this.injector });
  }

  protected cityValue(name: keyof NamesForm): string {
    return this.cityModel()[name];
  }

  /** The inputs are bound by hand: in a table row an empty name is not red until «حفظ». */
  protected typeCity(name: keyof NamesForm, event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.cityModel.update((typed) => ({ ...typed, [name]: value }));
  }

  protected cancelCity(): void {
    this.editing.set(null);
  }

  protected async saveCity(): Promise<void> {
    const governorate = this.chosen();
    const editing = this.editing();
    const cityForm = this.cityForm();
    if (!governorate || editing === null || cityForm().submitting()) {
      return;
    }
    this.cityError.set('');
    const saved = await submit(cityForm, async () => {
      const names = toNames(this.cityModel());
      try {
        await firstValueFrom(editing === NEW_ROW ? this.regions.addCity(governorate.id, names) : this.regions.updateCity(editing, names));
        return undefined;
      } catch (error: unknown) {
        if (!(error instanceof ApiError)) {
          throw error;
        }
        if (error.code === RegionErrors.cityNameTaken) {
          return { kind: 'server', message: error.message, fieldTree: cityForm.nameAr };
        }
        const fieldErrors = serverErrors(cityForm, error);
        if (fieldErrors.length === 0) {
          this.cityError.set(error.message);
        }
        return fieldErrors;
      }
    });
    if (saved && !this.cityError()) {
      this.editing.set(null);
      this.toast.success($localize`:@@regions.citySaved:المدينة اتحفظت.`);
      this.listed.reload();
    }
  }

  /** Enter saves the row, Esc leaves it. */
  protected keyInRow(event: KeyboardEvent): void {
    if (event.key === 'Enter') {
      event.preventDefault();
      void this.saveCity();
    } else if (event.key === 'Escape') {
      event.preventDefault();
      this.cancelCity();
    }
  }

  protected async runOnCity(action: RowAction, city: City): Promise<void> {
    const name = city.name;
    if (action === 'delete') {
      const sure = await this.confirm.ask({
        title: $localize`:@@regions.deleteCityTitle:تمسح مدينة «${name}:name:»؟`,
        message: $localize`:@@regions.deleteText:مش هينفع ترجّعها.`,
        confirmLabel: $localize`:@@regions.delete:امسح`,
        danger: true,
      });
      if (sure && (await this.change(this.regions.removeCity(city.id)))) {
        this.toast.success($localize`:@@regions.cityDeleted:مدينة «${name}:name:» اتمسحت.`);
      }
      return;
    }
    const stop = action === 'stop';
    if (
      stop &&
      !(await this.confirm.ask({
        title: $localize`:@@regions.stopCityTitle:توقف مدينة «${name}:name:»؟`,
        message: $localize`:@@regions.stopCityText:مش هتظهر في الاختيارات الجديدة. العملاء والمناديب اللي عليها يفضلوا زي ما هم، وتقدر ترجّعها في أي وقت.`,
        confirmLabel: $localize`:@@regions.stop:وقّف`,
      }))
    ) {
      return;
    }
    if (await this.change(this.regions.setCityActive(city.id, !stop))) {
      this.toast.success(stop ? $localize`:@@regions.cityStopped:مدينة «${name}:name:» اتوقفت.` : $localize`:@@regions.cityRestarted:مدينة «${name}:name:» رجعت.`);
    }
  }

  /** Runs a change and reads the list again; false (with a toast) when the server refused. */
  private async change(call: Observable<unknown>): Promise<boolean> {
    try {
      await firstValueFrom(call);
      return true;
    } catch (error: unknown) {
      this.failed(error);
      return false;
    } finally {
      this.listed.reload();
    }
  }

  private failed(error: unknown): void {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    this.toast.error(error.message);
  }
}

/** The new row's place holder: no counts yet, nothing to lock. */
const blankCity: City = { id: NEW_ROW, name: '', nameAr: '', nameEn: null, isActive: true, customers: 0, representatives: 0, canDelete: true };
