import { ChangeDetectionStrategy, Component, booleanAttribute, inject, input } from '@angular/core';
import { ListQuery } from '../list/list-query';
import { Button, ModalService } from '../ui';
import { RowKey, TableColumn } from '../ui/table/table.models';
import { ExportChoice, ExportDialog, ExportRequest } from './export-dialog';

/**
 * «تصدير Excel / PDF» at the top of a list (screen 15, 65). It opens the export dialog with what the
 * table shows right now: the list's filters, page and counts, the columns and the picked rows.
 *
 * ```html
 * <sr-export-button i18n-title title="فواتير البيع" path="sales/invoices/export" fileNamePrefix="sales-invoices"
 *                   [columns]="columns" [list]="list" [selection]="picked()" />
 * ```
 */
@Component({
  selector: 'sr-export-button',
  imports: [Button],
  template: `
    <button srButton type="button" [disabledReason]="list().total() === null ? waiting : ''" (click)="open()">
      <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true"><path d="M12 4v11m0 0-4-4m4 4 4-4M5 19h14" /></svg>
      <ng-container i18n="@@export.button">تصدير Excel / PDF</ng-container>
    </button>
  `,
  styles: `
    svg {
      fill: none;
      stroke: currentColor;
      stroke-width: 2;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExportButton {
  private readonly modal = inject(ModalService);

  /** The list's title («فواتير البيع»). */
  readonly title = input.required<string>();
  /** The module's export endpoint. */
  readonly path = input.required<string>();
  readonly fileNamePrefix = input.required<string>();
  readonly columns = input<readonly TableColumn<never>[]>([]);
  /** The file is every row of the filters with the server's own columns: only the file type is asked. */
  readonly whole = input(false, { transform: booleanAttribute });
  readonly list = input.required<ListQuery<unknown>>();
  readonly selection = input<readonly RowKey[]>([]);
  /** One more choice the export takes (`ExportChoice`). */
  readonly choice = input<ExportChoice>();

  protected readonly waiting = $localize`:@@export.waiting:استنى لما القايمة تحمّل.`;

  protected open(): void {
    const list = this.list();
    const request: ExportRequest = {
      title: this.title(),
      path: this.path(),
      fileNamePrefix: this.fileNamePrefix(),
      columns: this.columns(),
      filters: list.filters(),
      page: list.page(),
      pageSize: list.pageSize(),
      pageCount: list.items().length,
      total: list.total() ?? 0,
      selection: this.selection(),
      whole: this.whole(),
      fixedColumns: this.whole(),
      choice: this.choice(),
    };
    this.modal.open<boolean, ExportRequest>(ExportDialog, { data: request });
  }
}
