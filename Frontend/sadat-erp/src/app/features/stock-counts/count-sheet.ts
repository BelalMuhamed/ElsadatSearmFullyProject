import { formatNumber } from '../../shared/pipes/format.pipes';
import { countOf } from '../../shared/text/numbers';
import { SaveStockCountLine, StockCountLine } from './stock-counts.models';

/** A line on the screen: what is typed, next to what is saved. */
export interface SheetRow {
  readonly productId: number;
  /** The quantity as typed; '' = not counted. */
  readonly text: string;
  readonly note: string;
  readonly saved: StockCountLine;
}

/** The totals above the sheet, counted like the server's `StockCountRules.Totals`. */
export interface SheetTotals {
  readonly counted: number;
  readonly matching: number;
  readonly shortItems: number;
  readonly shortQuantity: number;
  /** Zero or negative. */
  readonly shortValue: number;
  readonly overItems: number;
  readonly overQuantity: number;
  readonly overValue: number;
  readonly netValue: number;
}

export function rowOf(line: StockCountLine, locale: string): SheetRow {
  return { productId: line.productId, text: formatNumber(locale, line.countedQuantity, 3), note: line.note ?? '', saved: line };
}

/** Counted − book; null until a valid quantity is typed. */
export function differenceOf(row: SheetRow): number | null {
  const counted = countOf(row.text);
  return counted === null || counted === undefined ? null : round(counted - row.saved.bookQuantity, 3);
}

/** The difference at cost, in pounds and piastres; null until counted, or when costs are hidden. */
export function valueOf(row: SheetRow): number | null {
  const difference = differenceOf(row);
  return difference === null || row.saved.unitCost === null ? null : round(difference * row.saved.unitCost, 2);
}

/** Typed, but not a quantity. */
export function isInvalid(row: SheetRow): boolean {
  return countOf(row.text) === undefined;
}

export function isDirty(row: SheetRow): boolean {
  return countOf(row.text) !== row.saved.countedQuantity || noteOf(row) !== row.saved.note;
}

export function toSave(row: SheetRow): SaveStockCountLine {
  return { productId: row.productId, countedQuantity: countOf(row.text) ?? null, note: noteOf(row) };
}

/**
 * The server's lines over the ones on the screen: what is typed and not saved yet stays, and so
 * does the line being typed in (`editing`); every other line takes what the server has, so what a
 * colleague counted shows.
 */
export function merge(rows: readonly SheetRow[], lines: readonly StockCountLine[], editing: number | null, locale: string): SheetRow[] {
  const shown = new Map(rows.map((row) => [row.productId, row]));
  return lines.map((saved) => {
    const row = shown.get(saved.productId);
    const kept = row && (row.productId === editing || (isDirty(row) && isDirty({ ...row, saved })));
    return kept ? { ...row, saved } : rowOf(saved, locale);
  });
}

export function totalsOf(rows: readonly SheetRow[]): SheetTotals {
  const totals = { counted: 0, matching: 0, shortItems: 0, shortQuantity: 0, shortValue: 0, overItems: 0, overQuantity: 0, overValue: 0 };
  for (const row of rows) {
    const difference = differenceOf(row);
    if (difference === null) {
      continue;
    }
    const value = valueOf(row) ?? 0;
    totals.counted++;
    if (difference === 0) {
      totals.matching++;
    } else if (difference < 0) {
      totals.shortItems++;
      totals.shortQuantity = round(totals.shortQuantity - difference, 3);
      totals.shortValue = round(totals.shortValue + value, 2);
    } else {
      totals.overItems++;
      totals.overQuantity = round(totals.overQuantity + difference, 3);
      totals.overValue = round(totals.overValue + value, 2);
    }
  }
  return { ...totals, netValue: round(totals.shortValue + totals.overValue, 2) };
}

function noteOf(row: SheetRow): string | null {
  return row.note.trim() || null;
}

/** Half away from zero, like the server; `toFixed` first drops what binary fractions add. */
function round(value: number, decimals: number): number {
  const scale = 10 ** decimals;
  const rounded = Math.round(Number((Math.abs(value) * scale).toFixed(6))) / scale;
  return value < 0 && rounded ? -rounded : rounded;
}
