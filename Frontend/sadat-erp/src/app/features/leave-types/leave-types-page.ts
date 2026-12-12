import { ChangeDetectionStrategy, Component, ElementRef, Injector, afterNextRender, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { form, schema, submit, validate } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { Observable, firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AdminPermissions } from '../../core/permissions/permission-codes';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { NamesForm, nameRules, toNames } from '../../shared/forms/names';
import { HasUnsavedChanges } from '../../shared/forms/unsaved-changes';
import { SrNumberPipe } from '../../shared/pipes/format.pipes';
import { countDays } from '../../shared/text/counts';
import { latinDigits } from '../../shared/text/fold';
import {
  Button,
  CellDef,
  Chip,
  ConfirmService,
  Crumb,
  InputControl,
  IsoDay,
  MenuButton,
  MenuItem,
  ModalService,
  PageHeader,
  Skeleton,
  State,
  Switch,
  Table,
  TableColumn,
  TableHead,
  TableNote,
  ToastService,
  addDays,
  formatDay,
  formatDayRange,
  monthNames,
  monthWeeks,
  parseDay,
} from '../../shared/ui';
import { HolidayModal, HolidayModalData, HolidayModalResult } from './holiday-modal';
import { Holiday, LeaveErrors, LeaveLimits, LeaveType, LeaveTypeRequest } from './leave-types.models';
import { LeaveTypesService } from './leave-types.service';

type RowAction = 'stop' | 'restart' | 'delete';

/** The id of the row being added at the end of the table. */
const NEW_ROW = -1;

/** A leave type as it is typed in its row; the days as text, empty = «مفتوح». */
interface LeaveTypeForm extends NamesForm {
  annualDays: string;
  isPaid: boolean;
}

const whole = /^\d+$/;

const leaveTypeSchema = schema<LeaveTypeForm>((path) => {
  nameRules(path.nameAr, path.nameEn);
  validate(path.annualDays, ({ value }) => {
    const typed = latinDigits(value()).trim();
    const days = Number(typed);
    return !typed || (whole.test(typed) && days >= LeaveLimits.minAnnualDays && days <= LeaveLimits.maxAnnualDays)
      ? null
      : {
          kind: 'range',
          message: $localize`:@@leaveTypes.invalidDays:من ${LeaveLimits.minAnnualDays}:min: لـ ${LeaveLimits.maxAnnualDays}:max: يوم. لو مفتوحة سيبها فاضية.`,
        };
  });
});

function toLeaveTypeForm(type?: LeaveType): LeaveTypeForm {
  return { nameAr: type?.nameAr ?? '', nameEn: type?.nameEn ?? '', annualDays: type?.annualDays?.toString() ?? '', isPaid: type?.isPaid ?? true };
}

function toRequest(typed: LeaveTypeForm): LeaveTypeRequest {
  const days = latinDigits(typed.annualDays).trim();
  return { ...toNames(typed), annualDays: days ? Number(days) : null, isPaid: typed.isPaid };
}

/** One small month of «السنة على بعضها»: its weeks from Saturday, each day with its holidays' names. */
interface MiniMonth {
  readonly name: string;
  readonly weeks: readonly (readonly (MiniDay | null)[])[];
  /** «مارس: ٣ أيام عطلة», for screen readers. */
  readonly label: string;
}

interface MiniDay {
  readonly day: IsoDay;
  /** The holidays on it; empty = a working day. */
  readonly names: readonly string[];
  readonly title: string;
}

/**
 * Screen 77 — leave types and public holidays (M2-S3). A leave type is added and edited in its own
 * row, like the cities; one with balances or requests can only be stopped. The holidays are one
 * year at a time (`?year=` in the URL, arrows to the years around it), opened in a modal, and
 * coloured on the year's 12 small months.
 */
@Component({
  selector: 'sr-leave-types-page',
  imports: [Button, CellDef, Chip, InputControl, MenuButton, PageHeader, Skeleton, SrNumberPipe, State, Switch, Table, TableHead, TableNote],
  templateUrl: './leave-types-page.html',
  styleUrl: './leave-types-page.scss',
  host: { '(window:beforeunload)': 'warnOnClose($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LeaveTypesPage implements HasUnsavedChanges {
  private readonly service = inject(LeaveTypesService);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly confirm = inject(ConfirmService);
  private readonly modal = inject(ModalService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  /** The holidays' year, from the URL's query; none = this year. */
  readonly year = input<string>();

  protected readonly title = $localize`:@@leaveTypes.title:أنواع الإجازات والعطلات الرسمية`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.admin:الإدارة` }, { label: $localize`:@@nav.admin.leaveTypes:الإجازات والعطلات` }];

  // ---- What I may do -------------------------------------------------------------------------

  protected readonly canCreate = computed(() => this.auth.can(AdminPermissions.leaveTypesCreate));
  protected readonly canUpdate = computed(() => this.auth.can(AdminPermissions.leaveTypesUpdate));
  private readonly canDelete = computed(() => this.auth.can(AdminPermissions.leaveTypesDelete));
  /** A holiday opens in the modal for whoever may change or delete it. */
  protected readonly canOpenHoliday = computed(() => this.canUpdate() || this.canDelete());

  // ---- Leave types ---------------------------------------------------------------------------

  protected readonly types = rxResource({ stream: () => this.service.list() });
  protected readonly typesError = computed(() => resourceError(this.types.error()));

  /** The type in edit (`NEW_ROW` for a new one). */
  protected readonly editing = signal<number | null>(null);
  private readonly typeModel = signal(toLeaveTypeForm());
  /** The row when the edit started, to tell whether anything was typed. */
  private readonly typeStart = signal(toLeaveTypeForm());
  /** A new form per edit: a server error («name taken») left from the last edit must not stay. */
  protected readonly typeForm = signal(this.newTypeForm());
  protected readonly typeError = signal('');
  protected readonly errorOf = errorOf;
  protected readonly saveFirstText = $localize`:@@leaveTypes.saveFirst:احفظ النوع اللي بتعدّله الأول`;

  protected readonly rows = computed<readonly LeaveType[]>(() => {
    const list = this.types.hasValue() ? this.types.value() : [];
    return this.editing() === NEW_ROW ? [...list, blankType] : list;
  });
  protected readonly rowKey = (type: LeaveType) => type.id;
  protected readonly rowTone = (type: LeaveType) => (type.id === this.editing() ? ('sel' as const) : ('' as const));

  protected readonly columns: readonly TableColumn<LeaveType>[] = [
    { key: 'nameAr', header: $localize`:@@regions.colAr:بالعربي` },
    { key: 'nameEn', header: $localize`:@@regions.colEn:بالإنجليزي` },
    { key: 'annualDays', header: $localize`:@@leaveTypes.annualDays:أيام في السنة`, kind: 'number', width: '120px' },
    { key: 'isPaid', header: $localize`:@@leaveTypes.paid:مدفوعة`, width: '130px' },
    { key: 'actions', header: $localize`:@@regions.actions:إجراءات`, hideHeader: true, width: '170px' },
  ];

  protected typeActions(type: LeaveType): readonly MenuItem<RowAction>[] {
    return [
      ...(this.canUpdate()
        ? [
            type.isActive
              ? { id: 'stop' as const, label: $localize`:@@regions.stop:وقّف` }
              : { id: 'restart' as const, label: $localize`:@@regions.restart:رجّع` },
          ]
        : []),
      ...(this.canDelete()
        ? [
            {
              id: 'delete' as const,
              label: $localize`:@@regions.delete:امسح`,
              danger: true,
              disabledReason: type.canDelete ? '' : $localize`:@@leaveTypes.inUse:فيه موظفين عندهم رصيد أو طلبات منه. وقّفه بدل ما تمسحه.`,
            },
          ]
        : []),
    ];
  }

  protected startType(type?: LeaveType): void {
    this.typeStart.set(toLeaveTypeForm(type));
    this.typeModel.set(toLeaveTypeForm(type));
    this.typeForm.set(this.newTypeForm());
    this.typeError.set('');
    this.editing.set(type?.id ?? NEW_ROW);
    afterNextRender(() => this.host.nativeElement.querySelector<HTMLInputElement>('tr.sel input')?.focus(), { injector: this.injector });
  }

  private newTypeForm() {
    return form(this.typeModel, leaveTypeSchema, { injector: this.injector });
  }

  protected typed<K extends keyof LeaveTypeForm>(name: K): LeaveTypeForm[K] {
    return this.typeModel()[name];
  }

  /** The inputs are bound by hand: in a table row an empty name is not red until «حفظ». */
  protected typeIn(name: 'nameAr' | 'nameEn' | 'annualDays', event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.typeModel.update((typed) => ({ ...typed, [name]: value }));
  }

  protected setPaid(paid: boolean): void {
    this.typeModel.update((typed) => ({ ...typed, isPaid: paid }));
  }

  protected cancelType(): void {
    this.editing.set(null);
  }

  protected async saveType(): Promise<void> {
    const editing = this.editing();
    const typeForm = this.typeForm();
    if (editing === null || typeForm().submitting()) {
      return;
    }
    this.typeError.set('');
    const saved = await submit(typeForm, async () => {
      const body = toRequest(this.typeModel());
      try {
        await firstValueFrom(editing === NEW_ROW ? this.service.add(body) : this.service.update(editing, body));
        return undefined;
      } catch (error: unknown) {
        if (!(error instanceof ApiError)) {
          throw error;
        }
        if (error.code === LeaveErrors.leaveTypeNameTaken) {
          return { kind: 'server', message: error.message, fieldTree: typeForm.nameAr };
        }
        const fieldErrors = serverErrors(typeForm, error);
        if (fieldErrors.length === 0) {
          this.typeError.set(error.message);
        }
        return fieldErrors;
      }
    });
    if (saved && !this.typeError()) {
      this.editing.set(null);
      this.toast.success($localize`:@@leaveTypes.saved:نوع الإجازة اتحفظ.`);
      this.types.reload();
    }
  }

  /** Enter saves the row, Esc leaves it. */
  protected keyInRow(event: KeyboardEvent): void {
    if (event.key === 'Enter') {
      event.preventDefault();
      void this.saveType();
    } else if (event.key === 'Escape') {
      event.preventDefault();
      this.cancelType();
    }
  }

  protected async runOnType(action: RowAction, type: LeaveType): Promise<void> {
    const name = type.name;
    if (action === 'delete') {
      const sure = await this.confirm.ask({
        title: $localize`:@@leaveTypes.deleteTitle:تمسح نوع «${name}:name:»؟`,
        message: $localize`:@@leaveTypes.deleteText:مش هينفع ترجّعه.`,
        confirmLabel: $localize`:@@regions.delete:امسح`,
        danger: true,
      });
      if (sure && (await this.changeType(this.service.remove(type.id)))) {
        this.toast.success($localize`:@@leaveTypes.deleted:نوع «${name}:name:» اتمسح.`);
      }
      return;
    }
    const stop = action === 'stop';
    if (
      stop &&
      !(await this.confirm.ask({
        title: $localize`:@@leaveTypes.stopTitle:توقف نوع «${name}:name:»؟`,
        message: $localize`:@@leaveTypes.stopText:مش هيظهر في طلبات الإجازة الجديدة. الأرصدة والطلبات اللي عليه تفضل زي ما هي، وتقدر ترجّعه في أي وقت.`,
        confirmLabel: $localize`:@@regions.stop:وقّف`,
      }))
    ) {
      return;
    }
    if (await this.changeType(this.service.setActive(type.id, !stop))) {
      this.toast.success(stop ? $localize`:@@leaveTypes.stoppedToast:نوع «${name}:name:» اتوقف.` : $localize`:@@leaveTypes.restarted:نوع «${name}:name:» رجع.`);
    }
  }

  /** Runs a change and reads the types again; false (with a toast) when the server refused. */
  private async changeType(call: Observable<unknown>): Promise<boolean> {
    try {
      await firstValueFrom(call);
      return true;
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      this.toast.error(error.message);
      return false;
    } finally {
      this.types.reload();
    }
  }

  hasUnsavedChanges(): boolean {
    const typed = this.typeModel();
    const start = this.typeStart();
    return (
      this.editing() !== null &&
      (typed.nameAr !== start.nameAr || typed.nameEn !== start.nameEn || typed.annualDays !== start.annualDays || typed.isPaid !== start.isPaid)
    );
  }

  /** The browser's own question before closing the tab. */
  protected warnOnClose(event: BeforeUnloadEvent): void {
    if (this.hasUnsavedChanges() && this.auth.user()) {
      event.preventDefault();
    }
  }

  // ---- Holidays ------------------------------------------------------------------------------

  /** The year asked for in the URL, when it is a year the server takes. */
  private readonly askedYear = computed(() => {
    const year = Number(this.year());
    return Number.isInteger(year) && year >= LeaveLimits.minYear && year <= LeaveLimits.maxYear ? year : undefined;
  });
  protected readonly holidays = rxResource({ params: () => ({ year: this.askedYear() }), stream: ({ params }) => this.service.holidays(params.year) });
  protected readonly holidaysError = computed(() => resourceError(this.holidays.error()));
  /** The year on screen: the server's answer, kept while the next one loads. */
  protected readonly shownYear = linkedSignal<number | undefined, number | null>({
    source: () => (this.holidays.hasValue() ? this.holidays.value().year : undefined),
    computation: (year, previous) => year ?? previous?.value ?? this.askedYear() ?? null,
  });
  protected readonly addHolidayHint = $localize`:@@holidays.noneHint:ضيف أعياد السنة من «+ عطلة».`;
  protected readonly items = computed(() => (this.holidays.hasValue() ? this.holidays.value().items : []));

  protected yearText(year: number): string {
    return new Intl.NumberFormat(this.language.intlLocale(), { useGrouping: false }).format(year);
  }

  protected holidayDays(holiday: Holiday): string {
    return formatDayRange(this.language.intlLocale(), holiday.fromDate, holiday.toDate);
  }

  protected canGo(step: number): boolean {
    const year = this.shownYear();
    return year !== null && year + step >= LeaveLimits.minYear && year + step <= LeaveLimits.maxYear;
  }

  protected goToYear(step: number): void {
    const year = this.shownYear();
    if (year !== null && this.canGo(step)) {
      void this.router.navigate([], { queryParams: { year: year + step }, queryParamsHandling: 'merge' });
    }
  }

  protected async openHoliday(holiday?: Holiday): Promise<void> {
    const data: HolidayModalData = { holiday, year: this.shownYear() ?? new Date().getFullYear() };
    const result = await firstValueFrom(this.modal.open<HolidayModalResult, HolidayModalData>(HolidayModal, { data }).closed);
    if (!result) {
      return;
    }
    if ('deleted' in result) {
      this.toast.success($localize`:@@holidays.deleted:العطلة اتمسحت.`);
      this.holidays.reload();
      return;
    }
    this.toast.success($localize`:@@holidays.saved:العطلة اتحفظت.`);
    const year = parseDay(result.saved)!.getUTCFullYear();
    if (year === this.shownYear()) {
      this.holidays.reload();
    } else {
      // Saved in another year: show that year, where it is.
      await this.router.navigate([], { queryParams: { year }, queryParamsHandling: 'merge' });
    }
  }

  // ---- «السنة على بعضها» -----------------------------------------------------------------------

  /** Each holiday day of the shown year with the names of the holidays on it (two may meet). */
  private readonly holidayNames = computed(() => {
    const names = new Map<IsoDay, string[]>();
    for (const holiday of this.items()) {
      for (let day = holiday.fromDate; day <= holiday.toDate; day = addDays(day, 1)) {
        names.set(day, [...(names.get(day) ?? []), holiday.name]);
      }
    }
    return names;
  });

  protected readonly months = computed<readonly MiniMonth[]>(() => {
    const year = this.shownYear();
    if (year === null) {
      return [];
    }
    const locale = this.language.intlLocale();
    const holidayNames = this.holidayNames();
    return monthNames(locale).map((name, month) => {
      let off = 0;
      const weeks = monthWeeks(year, month).map((week) =>
        week.map((day) => {
          if (!day) {
            return null;
          }
          const names = holidayNames.get(day) ?? [];
          off += names.length ? 1 : 0;
          const title = names.length ? `${formatDay(locale, day, { day: 'numeric', month: 'long' })} · ${names.join('، ')}` : '';
          return { day, names, title };
        }),
      );
      const days = countDays(locale, off);
      return { name, weeks, label: $localize`:@@holidays.monthLabel:${name}:month: · عطلات: ${days}:days:` };
    });
  });
}

/** The new row's place holder. */
const blankType: LeaveType = { id: NEW_ROW, name: '', nameAr: '', nameEn: null, annualDays: null, isPaid: true, isActive: true, canDelete: true };
