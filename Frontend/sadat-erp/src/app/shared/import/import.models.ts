/**
 * The import contract (FE-S4, D60): what the backend import engine answers after reading an
 * Excel file, the same for every module (customers, suppliers, invoice lines, stock count…).
 * The column headers and messages come already in the request's language.
 */

/** One column the module reads, in the file's expected order. */
export interface ImportColumn {
  /** Stable name; `ImportRow.values` and `ImportCellError.column` use it. */
  readonly key: string;
  /** The header as written in the template file («الموبايل»). */
  readonly header: string;
  readonly required: boolean;
}

/** Why a row can't be added. `column` null = the whole row (e.g. the same phone twice in the file). */
export interface ImportCellError {
  readonly column: string | null;
  /** «الرقم ناقص — لازم ١١ رقم», «طنطه مش موجودة · تقصد «طنطا»؟». */
  readonly message: string;
}

/** One data row of the file. */
export interface ImportRow {
  /** The row number in Excel (the header is row 1), so the user finds it in the file. */
  readonly row: number;
  /** The cell text by column key; null for an empty cell. */
  readonly values: Readonly<Record<string, string | null>>;
  /** Empty = the row is valid. */
  readonly errors: readonly ImportCellError[];
  /** What a valid row will change («هيتغير من 58 لـ 60»); null or left out when there is nothing to say. */
  readonly note?: string | null;
}

/** The review of an uploaded file (screen 74, step 2). */
export interface ImportPreview {
  readonly fileName: string;
  readonly columns: readonly ImportColumn[];
  /** Every data row, valid and not (at most `IMPORT_MAX_ROWS`). */
  readonly rows: readonly ImportRow[];
  readonly validCount: number;
  readonly invalidCount: number;
}

/** The answer to «ضيف السليمين» (step 3). */
export interface ImportResult {
  /** Rows added. */
  readonly added: number;
  /**
   * Rows not added: they had errors when the file was sent again (D61), with why — the review's
   * invalid rows plus any that broke meanwhile (a phone registered by someone else).
   */
  readonly skipped: readonly ImportRow[];
}

/** The biggest file accepted (same as attachments, F10). */
export const IMPORT_MAX_BYTES = 10 * 1024 * 1024;

/** The most data rows in one file (same as an export, D45). */
export const IMPORT_MAX_ROWS = 5000;
