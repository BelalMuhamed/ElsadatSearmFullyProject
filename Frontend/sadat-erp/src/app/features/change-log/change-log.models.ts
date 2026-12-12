/** One field before and after (contract M2 §2.6). */
export interface ChangeLogField {
  /** The property's name. */
  readonly field: string;
  /** What the reader sees («سعر البيع»). */
  readonly label: string;
  /** Before, as text; null when it was empty. */
  readonly old: string | null;
  /** After, as text; null when it became empty. */
  readonly new: string | null;
}

/** What «افتح» opens; the screen turns the kind into a page (D78, `change-log-links.ts`). */
export interface ChangeLogLink {
  /** The entity's name, e.g. `ApplicationUser`. */
  readonly kind: string;
  readonly id: string;
}

/** One line of `GET /api/change-log`. */
export interface ChangeLogItem {
  readonly id: number;
  /** UTC. */
  readonly occurredAt: string;
  /** Null = the system. */
  readonly userId: string | null;
  /** The name at the time, or «السيستم». */
  readonly userName: string;
  readonly area: string;
  /** The screen's name in the request's language. */
  readonly areaName: string;
  /** The sentence: «عدّل «نايل»». */
  readonly title: string;
  readonly reference: string | null;
  readonly changes: readonly ChangeLogField[];
  /** What the user wrote, e.g. a reason. */
  readonly note: string | null;
  /** Null when the thing was deleted. */
  readonly link: ChangeLogLink | null;
}

/** `GET /api/change-log/filters`: only people and screens that have lines. */
export interface ChangeLogFilterChoices {
  readonly users: readonly { readonly id: string; readonly name: string }[];
  readonly areas: readonly { readonly code: string; readonly name: string }[];
}
