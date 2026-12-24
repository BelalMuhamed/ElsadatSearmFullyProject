import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { PurchasesPermissions } from '../../core/permissions/permission-codes';
import { openPdf } from '../../shared/export/open-pdf';
import { SrNumberPipe, formatDate } from '../../shared/pipes/format.pipes';
import { countItems, countUnits } from '../../shared/text/counts';
import { Button, CellDef, Crumb, Note, PageHeader, Skeleton, State, Table, TableColumn, ToastService } from '../../shared/ui';
import { PurchaseReceiptSlip } from './purchase-invoices.models';
import { PurchaseInvoicesService } from './purchase-invoices.service';

type SlipLine = PurchaseReceiptSlip['lines'][number];

/**
 * «إذن استلام»: what one warehouse received of an invoice, without any price, for its keeper to check
 * the goods against (M6-S6). The keeper needs no purchases permission (D170); the server answers
 * «not found» to anyone else who may not view invoices.
 */
@Component({
  selector: 'sr-purchase-receipt-page',
  imports: [Button, CellDef, Note, PageHeader, RouterLink, Skeleton, SrNumberPipe, State, Table],
  template: `
    <sr-page-header [crumbs]="crumbs()" [heading]="heading()" [sub]="sub()">
      @if (slip(); as shown) {
        @if (canOpenInvoice()) {
          <a srButton [routerLink]="['/purchases/invoices', shown.invoiceId]" i18n="@@purchase.open">افتح الفاتورة</a>
        }
        <button srButton variant="primary" type="button" [loading]="printing()" (click)="print()" i18n="@@deactivate.print">اطبع الإذن</button>
      }
    </sr-page-header>

    @if (error(); as failure) {
      <sr-state kind="error" i18n-heading="@@purchase.slipFailed" heading="مقدرناش نفتح إذن الاستلام" [error]="failure" [retryable]="failure.status !== 404" (retry)="reload()" />
    } @else if (slip(); as shown) {
      @if (shown.isCancelled) {
        <sr-note tone="bad" i18n="@@purchase.slipCancelled">الفاتورة دي اتلغت، والبضاعة خرجت من المخزن تاني.</sr-note>
      }
      <sr-table [caption]="heading()" [columns]="columns" [rows]="shown.lines" [rowKey]="lineKey" minWidth="460px">
        <ng-template srCell="quantity" [srCellOf]="shown.lines" let-row>{{ row.quantity | srNumber: 3 }}</ng-template>
      </sr-table>
    } @else {
      <sr-skeleton height="260px" />
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 16px;
      min-inline-size: 0;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PurchaseReceiptPage {
  private readonly invoices = inject(PurchaseInvoicesService);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);

  /** The route's `:id` and `:warehouseId`. */
  readonly id = input.required<string>();
  readonly warehouseId = input.required<string>();

  private readonly loaded = rxResource({
    params: () => ({ id: Number(this.id()), warehouseId: Number(this.warehouseId()) }),
    stream: ({ params }) => this.invoices.receipt(params.id, params.warehouseId),
  });
  protected readonly slip = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  protected readonly error = computed(() => resourceError(this.loaded.error()));
  protected readonly canOpenInvoice = computed(() => this.auth.can(PurchasesPermissions.invoicesView));

  protected readonly heading = computed(() => {
    const slip = this.slip();
    return slip ? $localize`:@@purchase.slipHeading:إذن استلام ${slip.number}:number: · ${slip.warehouseName}:warehouse:` : $localize`:@@route.purchaseReceipt:إذن استلام`;
  });
  protected readonly crumbs = computed<readonly Crumb[]>(() => {
    const own = { label: $localize`:@@route.purchaseReceipt:إذن استلام` };
    const slip = this.slip();
    return slip && this.canOpenInvoice()
      ? [
          { label: $localize`:@@nav.purchases.invoices:فواتير الشراء`, link: '/purchases/invoices' },
          { label: slip.number, link: `/purchases/invoices/${slip.invoiceId}` },
          own,
        ]
      : [{ label: $localize`:@@nav.stores:المخازن` }, own];
  });
  protected readonly sub = computed(() => {
    const slip = this.slip();
    if (!slip) {
      return '';
    }
    const locale = this.language.intlLocale();
    return [
      slip.supplierName,
      slip.supplierInvoiceNumber && $localize`:@@purchase.paperOf:ورقة المورد ${slip.supplierInvoiceNumber}:number:`,
      formatDate(locale, slip.confirmedAt, 'dateTime'),
      slip.confirmedBy,
      countItems(locale, slip.lines.length),
      countUnits(locale, slip.totalQuantity),
    ]
      .filter(Boolean)
      .join(' · ');
  });

  protected readonly lineKey = (line: SlipLine) => line.productId;
  protected readonly columns: readonly TableColumn<SlipLine>[] = [
    { key: 'code', header: $localize`:@@product.code:الكود`, kind: 'code', value: (line) => line.productCode, width: '140px' },
    { key: 'name', header: $localize`:@@purchase.product:المنتج`, value: (line) => line.productName },
    { key: 'quantity', header: $localize`:@@transfer.quantity:الكمية`, kind: 'number', width: '120px' },
  ];

  protected readonly printing = signal(false);

  protected async print(): Promise<void> {
    if (this.printing()) {
      return;
    }
    this.printing.set(true);
    try {
      await openPdf(this.document, this.invoices.printReceipt(Number(this.id()), Number(this.warehouseId())));
    } catch (failure: unknown) {
      if (!(failure instanceof ApiError)) {
        throw failure;
      }
      this.toast.error(failure.message);
    } finally {
      this.printing.set(false);
    }
  }

  protected reload(): void {
    this.loaded.reload();
  }
}
