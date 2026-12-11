import { PermissionCatalog } from '../../core/permissions/permission-catalog';
import { CellState } from './permission-matrix';

/** Permission ids. */
export type PermissionSet = ReadonlySet<number>;

/** A set with `id` put in, or taken out when it was in. */
export function flipped(set: PermissionSet, id: number): PermissionSet {
  const next = new Set(set);
  if (!next.delete(id)) {
    next.add(id);
  }
  return next;
}

/** A set with all of `ids` put in, or taken out. */
export function withAll(set: PermissionSet, ids: readonly number[], held: boolean): PermissionSet {
  const next = new Set(set);
  ids.forEach((id) => (held ? next.add(id) : next.delete(id)));
  return next;
}

/** What is in `a` and not in `b`. */
export function missingFrom(b: PermissionSet, a: PermissionSet): readonly number[] {
  return [...a].filter((id) => !b.has(id));
}

export function sameSet(a: PermissionSet, b: PermissionSet): boolean {
  return a.size === b.size && missingFrom(b, a).length === 0;
}

/** Every permission of the catalog in one list. */
export function catalogPermissions(catalog: PermissionCatalog) {
  return catalog.modules.flatMap((module) => module.screens.flatMap((screen) => screen.permissions));
}

/**
 * The grid's cells while a category is edited: what stays in it, what is being put in (`Granted`) and
 * what is being taken out (`Revoked`) of `base`.
 */
export function categoryStates(catalog: PermissionCatalog, base: PermissionSet, draft: PermissionSet): ReadonlyMap<number, CellState> {
  const states = new Map<number, CellState>();
  draft.forEach((id) => states.set(id, base.has(id) ? 'Category' : 'Granted'));
  missingFrom(draft, base).forEach((id) => states.set(id, 'Revoked'));
  catalogPermissions(catalog).forEach((permission) => permission.isBaseline && states.set(permission.id, 'Baseline'));
  return states;
}
