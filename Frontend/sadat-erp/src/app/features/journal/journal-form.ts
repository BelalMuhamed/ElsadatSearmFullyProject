import { ComboboxOption } from '../../shared/ui/combobox/combobox';
import { IsoDay } from '../../shared/ui/date/days';
import { latinDigits } from '../../shared/text/fold';
import { JournalEntryDetail, JournalLine, JournalLineRequest, ManualType, SaveJournalEntry } from './journal.models';

/** One line as it is typed: the amounts stay text until they are sent. */
export interface LineForm {
  /** Tells the rows apart while lines are added and removed. */
  key: number;
  account: ComboboxOption | null;
  description: string;
  debit: string;
  credit: string;
}

/** Screen 38's form. */
export interface EntryForm {
  entryDate: IsoDay | null;
  manualType: ManualType | '';
  referenceNo: string;
  description: string;
  lines: LineForm[];
}

/** The lines a new entry starts with (the design: two empty rows). */
export const STARTING_LINES = 2;

/** A positive amount with at most two decimals, grouping commas allowed (`3,200.50`, `٣٢٠٠`). */
const amountPattern = /^\d+(\.\d{1,2})?$/;

let nextKey = 0;

export function emptyLine(): LineForm {
  return { key: nextKey++, account: null, description: '', debit: '', credit: '' };
}

export function emptyEntry(entryDate: IsoDay): EntryForm {
  return {
    entryDate,
    manualType: '',
    referenceNo: '',
    description: '',
    lines: Array.from({ length: STARTING_LINES }, emptyLine),
  };
}

/** The account as a combobox choice. */
export function accountOption(line: Pick<JournalLine, 'accountId' | 'accountCode' | 'accountName'>): ComboboxOption {
  return { id: line.accountId, code: line.accountCode, label: line.accountName };
}

/** A saved draft in the form. */
export function toEntryForm(entry: JournalEntryDetail): EntryForm {
  return {
    entryDate: entry.entryDate,
    manualType: entry.manualType ?? '',
    referenceNo: entry.referenceNo ?? '',
    description: entry.description,
    lines: entry.lines.map((line) => ({
      key: nextKey++,
      account: accountOption(line),
      description: line.description ?? '',
      debit: line.debit ? String(line.debit) : '',
      credit: line.credit ? String(line.credit) : '',
    })),
  };
}

/** The typed amount without grouping, in Latin digits; '' when nothing is typed. */
function cleanAmount(text: string): string {
  return latinDigits(text).replace(/[,٬\s]/g, '').replace('٫', '.');
}

/** True when the text is empty or a valid amount. */
export function isAmount(text: string): boolean {
  const clean = cleanAmount(text);
  return clean === '' || amountPattern.test(clean);
}

/** The amount in piasters (whole numbers, so sums don't drift); 0 when empty or not a number. */
export function toPiasters(text: string): number {
  const clean = cleanAmount(text);
  return amountPattern.test(clean) ? Math.round(Number(clean) * 100) : 0;
}

/** Nothing typed on the line: it is left out when saving. */
export function isBlank(line: LineForm): boolean {
  return !line.account && !line.description.trim() && !cleanAmount(line.debit) && !cleanAmount(line.credit);
}

/** The two sides' totals and the difference, in pounds. */
export interface Balance {
  readonly debit: number;
  readonly credit: number;
  /** Debit − credit: above 0 the debit side is bigger. */
  readonly difference: number;
  /** Lines with an amount. */
  readonly filled: number;
}

export function balanceOf(lines: readonly LineForm[]): Balance {
  let debit = 0;
  let credit = 0;
  let filled = 0;
  for (const line of lines) {
    const d = toPiasters(line.debit);
    const c = toPiasters(line.credit);
    debit += d;
    credit += c;
    if (d > 0 || c > 0) {
      filled++;
    }
  }
  return { debit: debit / 100, credit: credit / 100, difference: (debit - credit) / 100, filled };
}

/** The form as the server takes it; `sent[i]` is the form index of the request's line i. */
export function toRequest(form: EntryForm, post: boolean): { readonly body: SaveJournalEntry; readonly sent: readonly number[] } {
  const sent: number[] = [];
  const lines: JournalLineRequest[] = [];
  form.lines.forEach((line, index) => {
    if (isBlank(line)) {
      return;
    }
    sent.push(index);
    lines.push({
      accountId: line.account ? Number(line.account.id) : null,
      description: line.description.trim() || null,
      debit: toPiasters(line.debit) / 100,
      credit: toPiasters(line.credit) / 100,
    });
  });
  return {
    body: {
      entryDate: form.entryDate,
      manualType: form.manualType || null,
      referenceNo: form.referenceNo.trim() || null,
      description: form.description.trim(),
      lines,
      post,
    },
    sent,
  };
}

/** A line error the server sent (`lines[2].debit`): the request's line and the field. */
export function lineErrorKey(key: string): { readonly line: number; readonly field: 'account' | 'description' | 'debit' | 'credit' } | null {
  const match = /^lines\[(\d+)\]\.(accountId|description|debit|credit)$/.exec(key);
  if (!match) {
    return null;
  }
  return { line: Number(match[1]), field: match[2] === 'accountId' ? 'account' : (match[2] as 'description' | 'debit' | 'credit') };
}
