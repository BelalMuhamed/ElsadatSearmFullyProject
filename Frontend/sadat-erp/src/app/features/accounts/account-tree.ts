import { AccountTreeItem } from './accounts.models';

/** An account as the tree shows it: open or closed, with or without sub-accounts. */
export interface TreeRow {
  readonly account: AccountTreeItem;
  /** It has sub-accounts in the list it was built from. */
  readonly hasChildren: boolean;
  readonly expanded: boolean;
  /** The accounts above it, root first: one guide line each, down the left of their group. */
  readonly guides: readonly number[];
}

/** The accounts that have sub-accounts in `items`. */
export function parentIds(items: readonly AccountTreeItem[]): ReadonlySet<number> {
  const ids = new Set<number>();
  for (const item of items) {
    if (item.parentId !== null) {
      ids.add(item.parentId);
    }
  }
  return ids;
}

/**
 * The rows to show, in the server's order (code order, D9): an account is shown when every
 * account above it is open. The flat list comes parents first, so one pass is enough.
 */
export function visibleRows(
  items: readonly AccountTreeItem[],
  expanded: ReadonlySet<number>,
): readonly TreeRow[] {
  const parents = parentIds(items);
  const listed = new Set(items.map((item) => item.id));
  const shown = new Set<number>();
  const guidesOf = new Map<number, readonly number[]>();
  const rows: TreeRow[] = [];
  for (const account of items) {
    const parent = account.parentId;
    const reachable =
      parent === null || !listed.has(parent) || (shown.has(parent) && expanded.has(parent));
    if (!reachable) {
      continue;
    }
    shown.add(account.id);
    const guides = parent !== null && guidesOf.has(parent) ? [...guidesOf.get(parent)!, parent] : [];
    guidesOf.set(account.id, guides);
    rows.push({
      account,
      hasChildren: parents.has(account.id),
      expanded: expanded.has(account.id),
      guides,
    });
  }
  return rows;
}

/** The accounts above `id`, nearest first; empty for a root or an account not in the list. */
export function ancestorIds(items: readonly AccountTreeItem[], id: number): readonly number[] {
  const byId = new Map(items.map((item) => [item.id, item]));
  const ids: number[] = [];
  let parent = byId.get(id)?.parentId ?? null;
  while (parent !== null && !ids.includes(parent)) {
    ids.push(parent);
    parent = byId.get(parent)?.parentId ?? null;
  }
  return ids;
}

/**
 * What is open when the tree loads: the five roots (so their first level shows), and the way to
 * the chosen account. With a search, every account on the way to a match is open.
 */
export function startingExpanded(
  items: readonly AccountTreeItem[],
  chosenId: number | null,
  searching: boolean,
): Set<number> {
  if (searching) {
    return new Set(parentIds(items));
  }
  const open = new Set(items.filter((item) => item.parentId === null).map((item) => item.id));
  if (chosenId !== null) {
    for (const id of ancestorIds(items, chosenId)) {
      open.add(id);
    }
  }
  return open;
}
