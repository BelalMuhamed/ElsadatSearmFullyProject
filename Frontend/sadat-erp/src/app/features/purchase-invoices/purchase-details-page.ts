import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AccountingPermissions, InventoryPermissions, PurchasesPermissions, purchasePriceCodes } from '../../core/permissions/permission-codes';
import { openPdf } from '../../shared/export/open-pdf';
import { SrMoneyPipe, SrNumberPipe, SrWhenPipe } from '../../shared/pipes/format.pipes';
import { countLines, countUnits, joined } from '../../shared/text/counts';
import { Button, Card, CellDef, Chip, Crumb, Note, PageHeader, Skeleton, State, Table, TableColumn, ToastService, formatDay } from '../../shared/ui';
import { PurchaseCancel } from './purchase-cancel';
import { PurchaseDraftActions } from './purchase-draft-actions';
import { PurchaseEvent, PurchaseInvoiceLine } from './purchase-invoices.models';
import { PurchaseInvoicesService } from './purchase-invoices.service';
import { purchaseLook } from './purchase-status';

const LIST = '/purchases/invoices';

const eventLabels: Readonly<Record<PurchaseEvent, string>> = {
  Created: $localize`:@@purchase.event.created:المسودة اتعملت`,
  Edited: $localize`:@@purchase.event.edited:المسودة اتعدّلت`,
  Confirmed: $localize`:@@purchase.event.confirmed:اتأكدت والبضاعة اتسكّنت`,
  CancelRequested: $localize`:@@purchase.event.requested:اتطلب إلغاؤها`,
  CancelRejected: $localize`:@@purchase.event.rejected:طلب الإلغاء اترفض`,
  Cancelled: $localize`:@@purchase.event.cancelled:اتلغت`,
};

/**
 * One purchase invoice, draft or confirmed (M6-S6, contract M6 §2.4); not in the design. Whoever may
 * view invoices sees its supplier, products and quantities; the amounts are drawn only for who sees
 * purchase prices (D174). Once confirmed it adds the warehouses that received it, its entries, and
 * cancelling: at once for an approver, a request for the others. Returns come in M6-S7.
 */
@Component({
  selector: 'sr-purchase-details-page',
  imports: [Button, Card, CellDef, Chip, Note, PageHeader, RouterLink, Skeleton, SrMoneyPipe, SrNumberPipe, SrWhenPipe, State, Table],
  templateUrl: './purchase-details-page.html',
  styleUrl: './purchase-details-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PurchaseDetailsPage {
  private readonly invoices = inject(PurchaseInvoicesService);
  private readonly drafts = inject(PurchaseDraftActions);
  private readonly cancelling = inject(PurchaseCancel);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);

  /** The route's `:id`. */
  readonly id = input.required<string>();

  private readonly loaded = rxResource({
    params: () => Number(this.id()),
    stream: ({ params }) => this.invoices.get(params),
  });
  protected readonly invoice = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  protected readonly error = computed(() => resourceError(this.loaded.error()));

  protected readonly showsPrices = computed(() => purchasePriceCodes.some((code) => this.auth.can(code)));
  protected readonly canOpenProduct = computed(() => this.auth.can(InventoryPermissions.productsView));
  protected readonly canOpenSupplier = computed(() => this.auth.can(PurchasesPermissions.suppliersView));
  protected readonly canOpenEntry = computed(() => this.auth.can(AccountingPermissions.journalView));
  protected readonly canConfirm = computed(() => this.auth.can(PurchasesPermissions.invoicesConfirm));
  protected readonly canEdit = computed(() => this.auth.can(PurchasesPermissions.invoicesUpdate));
  protected readonly canDelete = computed(() => this.auth.can(PurchasesPermissions.invoicesDelete));
  protected readonly canCancel = computed(() => this.auth.can(PurchasesPermissions.invoicesApprove));

  protected readonly heading = computed(() => {
    const invoice = this.invoice();
    if (!invoice) {
      return $localize`:@@route.purchase:فاتورة شراء`;
    }
    return invoice.number
      ? $localize`:@@purchase.numbered:فاتورة شراء ${invoice.number}:number:`
      : $localize`:@@purchase.draftOf:مسودة ${invoice.supplier.name}:supplier:`;
  });
  protected readonly sub = computed(() => {
    const invoice = this.invoice();
    if (!invoice) {
      return '';
    }
    const locale = this.language.intlLocale();
    return [invoice.number ? invoice.supplier.name : '', this.day(invoice.date), countLines(locale, invoice.lines.length), countUnits(locale, sum(invoice.lines))]
      .filter(Boolean)
      .join(' · ');
  });
  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.purchases:المشتريات` },
    { label: $localize`:@@nav.purchases.invoices:فواتير الشراء`, link: LIST },
    { label: this.invoice()?.number ?? (this.invoice() ? $localize`:@@journal.draft:مسودة` : this.heading()) },
  ]);
  protected readonly look = computed(() => {
    const invoice = this.invoice();
    return invoice && purchaseLook(invoice.status, invoice.cancelPending !== null);
  });

  // ---- The lines -----------------------------------------------------------------------------

  protected readonly columns = computed<readonly TableColumn<PurchaseInvoiceLine>[]>(() => [
    { key: 'code', header: $localize`:@@product.code:الكود`, kind: 'code', value: (line) => line.productCode, width: '110px' },
    { key: 'product', header: $localize`:@@purchase.product:المنتج` },
    { key: 'quantity', header: $localize`:@@transfer.quantity:الكمية`, kind: 'number', width: '90px' },
    ...(this.showsPrices()
      ? ([
          { key: 'unitPrice', header: $localize`:@@purchase.unitPrice:سعر الشراء`, kind: 'money', value: (line) => line.unitPrice, width: '110px' },
          { key: 'discount', header: $localize`:@@purchase.lineDiscount:خصم السطر`, kind: 'money', value: (line) => line.discountAmount || null, width: '100px' },
          { key: 'total', header: $localize`:@@journal.total:الإجمالي`, kind: 'money', value: (line) => line.lineTotal, width: '120px' },
        ] satisfies TableColumn<PurchaseInvoiceLine>[])
      : []),
  ]);

  // ---- After confirming ----------------------------------------------------------------------

  /** Each warehouse that received it, with how much. */
  protected readonly warehouses = computed(() => {
    const found = new Map<number, { readonly id: number; readonly name: string; readonly receipts: { readonly quantity: number }[] }>();
    for (const { warehouseId, warehouseName, quantity } of this.invoice()?.lines.flatMap((line) => line.receipts) ?? []) {
      const warehouse = found.get(warehouseId) ?? { id: warehouseId, name: warehouseName, receipts: [] };
      warehouse.receipts.push({ quantity });
      found.set(warehouseId, warehouse);
    }
    return [...found.values()].map(({ id, name, receipts }) => ({ id, name, units: countUnits(this.language.intlLocale(), sum(receipts)) }));
  });

  protected eventLabel(event: PurchaseEvent): string {
    return eventLabels[event];
  }

  protected day(value: string): string {
    return formatDay(this.language.intlLocale(), value);
  }

  // ---- Actions -------------------------------------------------------------------------------

  protected readonly busy = signal<'print' | 'delete' | 'cancel' | null>(null);

  protected async print(): Promise<void> {
    await this.run('print', async () => {
      try {
        await openPdf(this.document, this.invoices.print(Number(this.id())));
      } catch (failure: unknown) {
        if (!(failure instanceof ApiError)) {
          throw failure;
        }
        this.toast.error(failure.message);
      }
    });
  }

  protected async remove(): Promise<void> {
    await this.run('delete', async () => {
      const invoice = this.invoice();
      if (invoice && (await this.drafts.remove(invoice.id, invoice.supplier.name))) {
        void this.router.navigate([LIST]);
      }
    });
  }

  /** An approver cancels at once; whoever may only edit sends a request. */
  protected async cancel(): Promise<void> {
    await this.run('cancel', async () => {
      const invoice = this.invoice();
      if (!invoice?.number) {
        return;
      }
      const names = joined(
        this.language.intlLocale(),
        this.warehouses().map(({ name }) => name),
      );
      const asked = this.canCancel()
        ? await this.cancelling.now(invoice.id, invoice.number, names)
        : await this.cancelling.request(invoice.id, invoice.number);
      if (asked) {
        this.reload();
      }
    });
  }

  protected reload(): void {
    this.loaded.reload();
  }

  private async run(action: 'print' | 'delete' | 'cancel', work: () => Promise<void>): Promise<void> {
    if (this.busy()) {
      return;
    }
    this.busy.set(action);
    try {
      await work();
    } finally {
      this.busy.set(null);
    }
  }
}

/** Summed in thousandths: 0.1 + 0.2 pieces is 0.3. */
function sum(rows: readonly { readonly quantity: number }[]): number {
  return rows.reduce((total, { quantity }) => total + Math.round(quantity * 1000), 0) / 1000;
}
