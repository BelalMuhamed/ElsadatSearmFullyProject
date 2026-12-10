import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output, untracked } from '@angular/core';
import { LanguageService } from '../../core/i18n/language.service';
import { CatalogModule, CatalogPermission, CatalogScreen, PermissionCatalog, permissionActionLabel } from '../../core/permissions/permission-catalog';
import { formatNumber } from '../pipes/format.pipes';

/**
 * Where a user's permission comes from: the category, an exception either way, or everyone's
 * (`Baseline`). `None` = not held.
 */
export type CellState = 'Category' | 'Granted' | 'Revoked' | 'Baseline' | 'None';

const stateLabels: Readonly<Record<CellState, string>> = {
  Category: $localize`:@@matrix.category:من الفئة`,
  Granted: $localize`:@@matrix.granted:متضافة ليه`,
  Revoked: $localize`:@@matrix.revoked:متشالة منه`,
  Baseline: $localize`:@@matrix.baseline:أساسية لكل الناس`,
  None: $localize`:@@matrix.none:مش معاه`,
};

interface MatrixCell {
  readonly id: number;
  readonly state: CellState;
  /** The whole cell in words, for screen readers. */
  readonly label: string;
  /** Why it can't be changed; empty = it can. */
  readonly lock: string;
}

interface MatrixRow {
  readonly screen: CatalogScreen;
  /** One per action; null where the screen has no such action. */
  readonly cells: readonly (MatrixCell | null)[];
}

interface MatrixGroup {
  readonly module: CatalogModule;
  readonly open: boolean;
  readonly summary: string;
  readonly rows: readonly MatrixRow[];
}

/**
 * The permission grid (screen 11): the screens by module down the side, the actions across, one
 * cell per permission. It only shows the states it is given and reports the cell pressed; the page
 * keeps the draft. A module opens and closes; the ones with exceptions start open.
 *
 * ```html
 * <sr-permission-matrix [catalog]="catalog" [states]="states()" [editable]="editable()" (toggled)="flip($event)" />
 * ```
 */
@Component({
  selector: 'sr-permission-matrix',
  templateUrl: './permission-matrix.html',
  styleUrl: './permission-matrix.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PermissionMatrix {
  private readonly language = inject(LanguageService);

  readonly catalog = input.required<PermissionCatalog>();
  /** The state of each permission by id; one not here is `None`. */
  readonly states = input.required<ReadonlyMap<number, CellState>>();
  /** The permissions that can be changed. */
  readonly editable = input.required<ReadonlySet<number>>();
  /** Why the others can't. */
  readonly lockedReason = input('');

  /** The permission (id) whose cell was pressed. */
  readonly toggled = output<number>();

  protected readonly actions = computed(() =>
    this.catalog().actions.map((action) => ({ action, label: permissionActionLabel(action) })),
  );

  /** The open modules: those with exceptions, or all when there are none. Only a new catalog resets it. */
  private readonly open = linkedSignal<PermissionCatalog, ReadonlySet<string>>({
    source: this.catalog,
    computation: (catalog) => {
      const states = untracked(this.states);
      const withExceptions = catalog.modules.filter((module) => exceptions(module, states).total > 0);
      return new Set((withExceptions.length ? withExceptions : catalog.modules).map((module) => module.code));
    },
  });

  protected readonly groups = computed<readonly MatrixGroup[]>(() => {
    const open = this.open();
    return this.catalog().modules.map((module) => ({
      module,
      open: open.has(module.code),
      summary: this.summary(module),
      rows: open.has(module.code) ? module.screens.map((screen) => this.toRow(screen)) : [],
    }));
  });

  protected toggleModule(code: string): void {
    this.open.update((open) => {
      const next = new Set(open);
      if (!next.delete(code)) {
        next.add(code);
      }
      return next;
    });
  }

  protected press(cell: MatrixCell): void {
    if (!cell.lock) {
      this.toggled.emit(cell.id);
    }
  }

  private toRow(screen: CatalogScreen): MatrixRow {
    return {
      screen,
      cells: this.catalog().actions.map((action) => {
        const permission = screen.permissions.find((candidate) => candidate.action === action);
        return permission ? this.toCell(screen, permission) : null;
      }),
    };
  }

  private toCell(screen: CatalogScreen, permission: CatalogPermission): MatrixCell {
    const state = this.states().get(permission.id) ?? 'None';
    const lock = permission.isBaseline ? stateLabels.Baseline : this.editable().has(permission.id) ? '' : this.lockedReason();
    const name = `${screen.name} · ${permissionActionLabel(permission.action)}`;
    return { id: permission.id, state, label: `${name}: ${stateLabels[state]}`, lock };
  }

  /** «١٨ من الفئة · +١ · −١», or that it is just like the category. */
  private summary(module: CatalogModule): string {
    const permissions = module.screens.flatMap((screen) => screen.permissions);
    if (permissions.every((permission) => permission.isBaseline)) {
      return $localize`:@@matrix.moduleBaseline:أساسية لكل الناس، مقفولة`;
    }
    const { granted, revoked, category, total } = exceptions(module, this.states());
    if (total === 0) {
      return $localize`:@@matrix.moduleSame:زي الفئة بالظبط`;
    }
    const parts = [$localize`:@@matrix.moduleCategory:${this.number(category)}:count: من الفئة`];
    if (granted) {
      parts.push(`+${this.number(granted)}`);
    }
    if (revoked) {
      parts.push(`−${this.number(revoked)}`);
    }
    return parts.join(' · ');
  }

  private number(value: number): string {
    return formatNumber(this.language.intlLocale(), value, 0);
  }
}

/** How many of a module's permissions come from the category and how many are exceptions. */
function exceptions(module: CatalogModule, states: ReadonlyMap<number, CellState>) {
  const all = module.screens.flatMap((screen) => screen.permissions.map((permission) => states.get(permission.id)));
  const count = (state: CellState) => all.filter((candidate) => candidate === state).length;
  const granted = count('Granted');
  const revoked = count('Revoked');
  return { granted, revoked, category: count('Category') + revoked, total: granted + revoked };
}
