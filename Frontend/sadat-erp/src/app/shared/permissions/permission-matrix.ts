import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output, untracked } from '@angular/core';
import { LanguageService } from '../../core/i18n/language.service';
import { CatalogModule, CatalogPermission, CatalogScreen, PermissionCatalog, permissionActionLabel } from '../../core/permissions/permission-catalog';
import { formatNumber } from '../pipes/format.pipes';
import { foldText } from '../text/fold';
import { Button } from '../ui/button/button';
import { PermissionSet } from './permission-set';

/**
 * Where a user's permission comes from: the category, an exception either way, or everyone's
 * (`Baseline`). `None` = not held. In a category's grid: in it, being put in, or being taken out.
 */
export type CellState = 'Category' | 'Granted' | 'Revoked' | 'Baseline' | 'None';

/** Whose permissions the grid shows. */
export type MatrixKind = 'user' | 'category';

const userLabels: Readonly<Record<CellState, string>> = {
  Category: $localize`:@@matrix.category:من الفئة`,
  Granted: $localize`:@@matrix.granted:متضافة ليه`,
  Revoked: $localize`:@@matrix.revoked:متشالة منه`,
  Baseline: $localize`:@@matrix.baseline:أساسية لكل الناس`,
  None: $localize`:@@matrix.none:مش معاه`,
};

const categoryLabels: Readonly<Record<CellState, string>> = {
  Category: $localize`:@@matrix.inCategory:في الفئة`,
  Granted: $localize`:@@matrix.adding:هتتضاف`,
  Revoked: $localize`:@@matrix.removing:هتتشال`,
  Baseline: userLabels.Baseline,
  None: $localize`:@@matrix.notInCategory:مش في الفئة`,
};

/** A whole module put in the category, or taken out of it. */
export interface ModulePick {
  readonly ids: readonly number[];
  readonly held: boolean;
}

interface MatrixCell {
  readonly id: number;
  readonly state: CellState;
  /** The whole cell in words, for screen readers. */
  readonly label: string;
  /** Why it can't be changed; empty = it can. */
  readonly lock: string;
  /** Marked ▲. */
  readonly sensitive: boolean;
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
  /** What «حدد المجموعة كلها» / «شيل المجموعة كلها» would do; null = no such button. */
  readonly pick: ModulePick | null;
  readonly rows: readonly MatrixRow[];
}

/**
 * The permission grid (screens 11, 12 and 13): the screens by module down the side, the actions
 * across, one cell per permission. It only shows the states it is given and reports the cell pressed;
 * the page keeps the draft. A module opens and closes; those with something to show start open.
 * A category's grid also marks the sensitive permissions ▲ and picks a whole module at once.
 *
 * ```html
 * <sr-permission-matrix [catalog]="catalog" [states]="states()" [editable]="editable()" (toggled)="flip($event)" />
 * ```
 */
@Component({
  selector: 'sr-permission-matrix',
  imports: [Button],
  templateUrl: './permission-matrix.html',
  styleUrl: './permission-matrix.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PermissionMatrix {
  private readonly language = inject(LanguageService);

  readonly catalog = input.required<PermissionCatalog>();
  /** The state of each permission by id; one not here is `None`. */
  readonly states = input.required<ReadonlyMap<number, CellState>>();
  readonly kind = input<MatrixKind>('user');
  /** Shows only the screens and modules with this in their name. */
  readonly search = input('');
  /** The permissions that can be changed. */
  readonly editable = input.required<PermissionSet>();
  /** Why the others can't. */
  readonly lockedReason = input('');

  /** The permission (id) whose cell was pressed. */
  readonly toggled = output<number>();
  /** A whole module was picked or dropped (a category's grid). */
  readonly modulePicked = output<ModulePick>();

  private readonly labels = computed(() => (this.kind() === 'user' ? userLabels : categoryLabels));
  private readonly needle = computed(() => foldText(this.search()));

  protected readonly actions = computed(() =>
    this.catalog().actions.map((action) => ({ action, label: permissionActionLabel(action) })),
  );

  /**
   * The open modules: those with exceptions (in a category's grid, with anything in it), or all when
   * there are none. Only a new catalog resets it.
   */
  private readonly open = linkedSignal<PermissionCatalog, ReadonlySet<string>>({
    source: this.catalog,
    computation: (catalog) => {
      const states = untracked(this.states);
      const byUser = untracked(this.kind) === 'user';
      const worthShowing = catalog.modules.filter((module) => {
        const { total, category } = exceptions(module, states);
        return total > 0 || (!byUser && category > 0);
      });
      return new Set((worthShowing.length ? worthShowing : catalog.modules).map((module) => module.code));
    },
  });

  protected readonly groups = computed<readonly MatrixGroup[]>(() => {
    const opened = this.open();
    const needle = this.needle();
    return this.catalog().modules.flatMap((module) => {
      const screens = module.screens.filter(
        (screen) => !needle || foldText(module.name).includes(needle) || foldText(screen.name).includes(needle),
      );
      if (screens.length === 0) {
        return [];
      }
      const open = !!needle || opened.has(module.code);
      return [
        {
          module,
          open,
          summary: this.kind() === 'user' ? this.summary(module) : this.categorySummary(module),
          pick: open && !needle ? this.pickOf(module) : null,
          rows: open ? screens.map((screen) => this.toRow(screen)) : [],
        },
      ];
    });
  });

  protected toggleModule(code: string): void {
    if (this.needle()) {
      return; // everything found stays open
    }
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
    const labels = this.labels();
    const lock = permission.isBaseline ? labels.Baseline : this.editable().has(permission.id) ? '' : this.lockedReason();
    const sensitive = permission.isSensitive && this.kind() === 'category';
    const name = `${screen.name} · ${permissionActionLabel(permission.action)}`;
    const marked = sensitive ? $localize`:@@matrix.sensitiveLabel:${name}:name: (حساسة)` : name;
    return { id: permission.id, state, label: `${marked}: ${labels[state]}`, lock, sensitive };
  }

  /** Picks what is missing of the module, or drops it all when nothing is. */
  private pickOf(module: CatalogModule): ModulePick | null {
    if (this.kind() === 'user') {
      return null;
    }
    const states = this.states();
    const ids = permissionsOf(module)
      .filter((permission) => !permission.isBaseline && this.editable().has(permission.id))
      .map((permission) => permission.id);
    const missing = ids.some((id) => states.get(id) !== 'Category' && states.get(id) !== 'Granted');
    return ids.length ? { ids, held: missing } : null;
  }

  /** «١٨ من ٢٤ · +٤ · −٢». */
  private categorySummary(module: CatalogModule): string {
    const permissions = permissionsOf(module);
    const { granted, revoked, category, total } = exceptions(module, this.states());
    const baseline = permissions.filter((permission) => permission.isBaseline).length;
    const held = this.number(category - revoked + granted + baseline);
    const count = $localize`:@@matrix.moduleCount:${held}:held: من ${this.number(permissions.length)}:all:`;
    if (baseline === permissions.length) {
      return $localize`:@@matrix.moduleCountBaseline:${count}:count: · أساسية، مقفولة`;
    }
    return total === 0 ? count : [count, ...this.differences(granted, revoked)].join(' · ');
  }

  /** «١٨ من الفئة · +١ · −١», or that it is just like the category. */
  private summary(module: CatalogModule): string {
    if (permissionsOf(module).every((permission) => permission.isBaseline)) {
      return $localize`:@@matrix.moduleBaseline:أساسية لكل الناس، مقفولة`;
    }
    const { granted, revoked, category, total } = exceptions(module, this.states());
    if (total === 0) {
      return $localize`:@@matrix.moduleSame:زي الفئة بالظبط`;
    }
    return [$localize`:@@matrix.moduleCategory:${this.number(category)}:count: من الفئة`, ...this.differences(granted, revoked)].join(' · ');
  }

  private differences(granted: number, revoked: number): readonly string[] {
    return [...(granted ? [`+${this.number(granted)}`] : []), ...(revoked ? [`−${this.number(revoked)}`] : [])];
  }

  private number(value: number): string {
    return formatNumber(this.language.intlLocale(), value, 0);
  }
}

function permissionsOf(module: CatalogModule): readonly CatalogPermission[] {
  return module.screens.flatMap((screen) => screen.permissions);
}

/** How many of a module's permissions come from the category and how many are exceptions. */
function exceptions(module: CatalogModule, states: ReadonlyMap<number, CellState>) {
  const all = permissionsOf(module).map((permission) => states.get(permission.id));
  const count = (state: CellState) => all.filter((candidate) => candidate === state).length;
  const granted = count('Granted');
  const revoked = count('Revoked');
  return { granted, revoked, category: count('Category') + revoked, total: granted + revoked };
}
