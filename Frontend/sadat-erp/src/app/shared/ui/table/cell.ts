import { Directive, TemplateRef, inject, input } from '@angular/core';

/** What a cell template gets: the row (`let-row`), its position, and the column's key. */
export interface CellContext<T> {
  readonly $implicit: T;
  readonly index: number;
  readonly key: string;
}

/**
 * A cell drawn by the screen instead of the table's formatting (a chip, a name on two lines, the
 * action buttons). The name is the column's `key`; `*` draws the columns without their own. `srCellOf` takes the rows only so the template
 * knows the row's type.
 *
 * ```html
 * <sr-table [columns]="columns" [rows]="invoices()">
 *   <ng-template srCell="status" [srCellOf]="invoices()" let-row>
 *     <sr-chip [tone]="row.statusTone">{{ row.statusName }}</sr-chip>
 *   </ng-template>
 * </sr-table>
 * ```
 */
@Directive({ selector: 'ng-template[srCell]' })
export class CellDef<T> {
  /** The column's key. */
  readonly srCell = input.required<string>();
  /** The table's rows; only types `let-row`. */
  readonly srCellOf = input<readonly T[]>([]);

  readonly template = inject<TemplateRef<CellContext<T>>>(TemplateRef);

  // Angular's template type check calls this to type `let-row`; it never runs.
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  static ngTemplateContextGuard<T>(directive: CellDef<T>, context: unknown): context is CellContext<T> {
    return true;
  }
}

/** Content above the rows inside the table's card (tabs: «فيها أخطاء · ٦ / الكل · ١٢٠»). */
@Directive({ selector: '[srTableHead]' })
export class TableHead {}

/**
 * Content shown next to the count under the table («الصافي بالجنيه · النقاط الرمادي لسه متنزلتش»).
 *
 * ```html
 * <sr-table …><span srTableNote>الصافي بالجنيه</span></sr-table>
 * ```
 */
@Directive({ selector: '[srTableNote]' })
export class TableNote {}
