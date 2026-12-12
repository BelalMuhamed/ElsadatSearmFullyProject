import { ChangeDetectionStrategy, Component, ElementRef, Injector, afterNextRender, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { form, submit } from '@angular/forms/signals';
import { Observable, firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { HrPermissions } from '../../core/permissions/permission-codes';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { NamesForm, namesSchema, toNames, toNamesForm } from '../../shared/forms/names';
import { HasUnsavedChanges } from '../../shared/forms/unsaved-changes';
import { SrNumberPipe } from '../../shared/pipes/format.pipes';
import {
  Button,
  CellDef,
  Chip,
  ConfirmService,
  Crumb,
  InputControl,
  MenuButton,
  MenuItem,
  PageHeader,
  State,
  Table,
  TableColumn,
  TableHead,
  TableNote,
  ToastService,
} from '../../shared/ui';
import { Department, DepartmentErrors } from './departments.models';
import { DepartmentsService } from './departments.service';

type RowAction = 'stop' | 'restart' | 'delete';

/** The id of the row being added at the end of the table. */
const NEW_ROW = -1;

/**
 * «الموارد البشرية ← الأقسام» (D100, M2-S4): not in the design, built like the leave types. A
 * department is added and edited in its own row (D107); one an employee is or was in can only be
 * stopped, so it leaves the new choices and the old employees keep it.
 */
@Component({
  selector: 'sr-departments-page',
  imports: [Button, CellDef, Chip, InputControl, MenuButton, PageHeader, SrNumberPipe, State, Table, TableHead, TableNote],
  templateUrl: './departments-page.html',
  styleUrl: './departments-page.scss',
  host: { '(window:beforeunload)': 'warnOnClose($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DepartmentsPage implements HasUnsavedChanges {
  private readonly service = inject(DepartmentsService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  protected readonly title = $localize`:@@nav.hr.departments:الأقسام`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.hr:الموارد البشرية` }, { label: this.title }];

  protected readonly canCreate = computed(() => this.auth.can(HrPermissions.departmentsCreate));
  protected readonly canUpdate = computed(() => this.auth.can(HrPermissions.departmentsUpdate));
  private readonly canDelete = computed(() => this.auth.can(HrPermissions.departmentsDelete));

  protected readonly departments = rxResource({ stream: () => this.service.list() });
  protected readonly loadError = computed(() => resourceError(this.departments.error()));

  /** The department in edit (`NEW_ROW` for a new one). */
  protected readonly editing = signal<number | null>(null);
  private readonly model = signal(toNamesForm());
  /** The row when the edit started, to tell whether anything was typed. */
  private readonly start = signal(toNamesForm());
  /** A new form per edit: a server error («name taken») left from the last edit must not stay. */
  protected readonly nameForm = signal(this.newForm());
  protected readonly rowError = signal('');
  protected readonly errorOf = errorOf;
  protected readonly saveFirstText = $localize`:@@departments.saveFirst:احفظ القسم اللي بتعدّله الأول`;

  protected readonly rows = computed<readonly Department[]>(() => {
    const list = this.departments.hasValue() ? this.departments.value() : [];
    return this.editing() === NEW_ROW ? [...list, blankDepartment] : list;
  });
  protected readonly rowKey = (department: Department) => department.id;
  protected readonly rowTone = (department: Department) => (department.id === this.editing() ? ('sel' as const) : ('' as const));

  protected readonly columns: readonly TableColumn<Department>[] = [
    { key: 'nameAr', header: $localize`:@@regions.colAr:بالعربي` },
    { key: 'nameEn', header: $localize`:@@regions.colEn:بالإنجليزي` },
    { key: 'employees', header: $localize`:@@departments.employees:الموظفين`, kind: 'number', width: '110px' },
    { key: 'actions', header: $localize`:@@regions.actions:إجراءات`, hideHeader: true, width: '170px' },
  ];

  protected actions(department: Department): readonly MenuItem<RowAction>[] {
    return [
      ...(this.canUpdate()
        ? [
            department.isActive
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
              disabledReason: department.canDelete ? '' : $localize`:@@departments.inUse:عليه موظفين. وقّفه بدل ما تمسحه.`,
            },
          ]
        : []),
    ];
  }

  protected startEdit(department?: Department): void {
    this.start.set(toNamesForm(department));
    this.model.set(toNamesForm(department));
    this.nameForm.set(this.newForm());
    this.rowError.set('');
    this.editing.set(department?.id ?? NEW_ROW);
    afterNextRender(() => this.host.nativeElement.querySelector<HTMLInputElement>('tr.sel input')?.focus(), { injector: this.injector });
  }

  private newForm() {
    return form(this.model, namesSchema, { injector: this.injector });
  }

  protected typed(name: keyof NamesForm): string {
    return this.model()[name];
  }

  /** The inputs are bound by hand: in a table row an empty name is not red until «حفظ». */
  protected typeIn(name: keyof NamesForm, event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.model.update((typed) => ({ ...typed, [name]: value }));
  }

  protected cancel(): void {
    this.editing.set(null);
  }

  protected async save(): Promise<void> {
    const editing = this.editing();
    const nameForm = this.nameForm();
    if (editing === null || nameForm().submitting()) {
      return;
    }
    this.rowError.set('');
    const saved = await submit(nameForm, async () => {
      const body = toNames(this.model());
      try {
        await firstValueFrom(editing === NEW_ROW ? this.service.add(body) : this.service.update(editing, body));
        return undefined;
      } catch (error: unknown) {
        if (!(error instanceof ApiError)) {
          throw error;
        }
        if (error.code === DepartmentErrors.nameTaken) {
          return { kind: 'server', message: error.message, fieldTree: nameForm.nameAr };
        }
        const fieldErrors = serverErrors(nameForm, error);
        if (fieldErrors.length === 0) {
          this.rowError.set(error.message);
        }
        return fieldErrors;
      }
    });
    if (saved && !this.rowError()) {
      this.editing.set(null);
      this.toast.success($localize`:@@departments.saved:القسم اتحفظ.`);
      this.departments.reload();
    }
  }

  /** Enter saves the row, Esc leaves it. */
  protected keyInRow(event: KeyboardEvent): void {
    if (event.key === 'Enter') {
      event.preventDefault();
      void this.save();
    } else if (event.key === 'Escape') {
      event.preventDefault();
      this.cancel();
    }
  }

  protected async run(action: RowAction, department: Department): Promise<void> {
    const name = department.name;
    if (action === 'delete') {
      const sure = await this.confirm.ask({
        title: $localize`:@@departments.deleteTitle:تمسح قسم «${name}:name:»؟`,
        message: $localize`:@@departments.deleteText:مش هينفع ترجّعه.`,
        confirmLabel: $localize`:@@regions.delete:امسح`,
        danger: true,
      });
      if (sure && (await this.change(this.service.remove(department.id)))) {
        this.toast.success($localize`:@@departments.deleted:قسم «${name}:name:» اتمسح.`);
      }
      return;
    }
    const stop = action === 'stop';
    if (
      stop &&
      !(await this.confirm.ask({
        title: $localize`:@@departments.stopTitle:توقف قسم «${name}:name:»؟`,
        message: $localize`:@@departments.stopText:مش هيظهر لما تختار قسم لموظف جديد. الموظفين اللي عليه يفضلوا زي ما هم، وتقدر ترجّعه في أي وقت.`,
        confirmLabel: $localize`:@@regions.stop:وقّف`,
      }))
    ) {
      return;
    }
    if (await this.change(this.service.setActive(department.id, !stop))) {
      this.toast.success(stop ? $localize`:@@departments.stopped:قسم «${name}:name:» اتوقف.` : $localize`:@@departments.restarted:قسم «${name}:name:» رجع.`);
    }
  }

  /** Runs a change and reads the list again; false (with a toast) when the server refused. */
  private async change(call: Observable<unknown>): Promise<boolean> {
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
      this.departments.reload();
    }
  }

  hasUnsavedChanges(): boolean {
    const typed = this.model();
    const start = this.start();
    return this.editing() !== null && (typed.nameAr !== start.nameAr || typed.nameEn !== start.nameEn);
  }

  /** The browser's own question before closing the tab. */
  protected warnOnClose(event: BeforeUnloadEvent): void {
    if (this.hasUnsavedChanges() && this.auth.user()) {
      event.preventDefault();
    }
  }
}

/** The new row's place holder. */
const blankDepartment: Department = { id: NEW_ROW, name: '', nameAr: '', nameEn: null, isActive: true, employees: 0, canDelete: true };
