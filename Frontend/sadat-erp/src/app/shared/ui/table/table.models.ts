import { SrDateStyle } from '../../pipes/format.pipes';

/** What identifies a row: its id from the API. Selection and `track` use it. */
export type RowKey = string | number;

/**
 * How a column's value is shown (D57): the table formats it, so every list lines numbers up the same
 * way. `text` as is; `code` Latin mono, isolated from the Arabic line (INV-1040, phones);
 * `number` grouped; `money` grouped, decimals only when needed; `date` in Cairo time.
 * Numbers and money sit on the end side with tabular digits.
 */
export type ColumnKind = 'text' | 'code' | 'number' | 'money' | 'date';

/**
 * One column of an `sr-table`. The same list feeds the export dialog (D59), so `key` is the name the
 * module's export endpoint knows the column by.
 */
export interface TableColumn<T> {
  /** Stable name: the cell template's name (`srCell="customer"`) and the export column key. */
  readonly key: string;
  /** The header text, already in the interface language (`$localize`). */
  readonly header: string;
  /** How the value is shown; `text` when left out. Ignored when the column has a cell template. */
  readonly kind?: ColumnKind;
  /** The value; `row[key]` when left out. */
  readonly value?: (row: T) => unknown;
  /** The date style of a `date` column; `date` («١٨ أكتوبر ٢٠٢٦») when left out. */
  readonly dateStyle?: SrDateStyle;
  /** A fixed width, e.g. `120px` (the rest share what is left). */
  readonly width?: string;
  /** Stays in view while the table scrolls sideways (the first column only). */
  readonly pinned?: boolean;
  /** The header is read by screen readers only (the actions column). */
  readonly hideHeader?: boolean;
  /** False keeps the column out of the export dialog (actions, check boxes). */
  readonly exportable?: boolean;
  /** Extra classes on a row's cell, e.g. `cell-err` for a cell with an error (import review). */
  readonly cellClass?: (row: T) => string;
}

/** A row's background: `err` a row with an error, `sel` picked, `grp` a group heading row. */
export type RowTone = 'err' | 'sel' | 'grp' | '';

/** Page sizes offered under a table (D23 caps a page at 100). */
export const PAGE_SIZES: readonly number[] = [25, 50, 100];

/** The page size a list starts with. */
export const DEFAULT_PAGE_SIZE = 25;
