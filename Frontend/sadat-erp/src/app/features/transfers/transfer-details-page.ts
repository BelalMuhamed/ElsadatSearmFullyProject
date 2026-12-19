import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { InventoryPermissions } from '../../core/permissions/permission-codes';
import { openPdf } from '../../shared/export/open-pdf';
import { SrNumberPipe, formatDate } from '../../shared/pipes/format.pipes';
import { countItems, countUnits } from '../../shared/text/counts';
import { Button, CellDef, Crumb, Note, PageHeader, Skeleton, State, Table, TableColumn, ToastService } from '../../shared/ui';
import { TransferLine } from './transfers.models';
import { TransfersService } from './transfers.service';

/** One transfer with its lines, and its slip to print again (D143). It can't be changed (D128). */
@Component({
  selector: 'sr-transfer-details-page',
  imports: [Button, CellDef, Note, PageHeader, RouterLink, Skeleton, SrNumberPipe, State, Table],
  template: `
    <sr-page-header [crumbs]="crumbs()" [heading]="heading()" [sub]="sub()">
      @if (transfer()) {
        <button srButton variant="primary" type="button" [loading]="printing()" (click)="print()" i18n="@@deactivate.print">اطبع الإذن</button>
      }
    </sr-page-header>

    @if (error(); as failure) {
      <sr-state kind="error" i18n-heading="@@transfers.openFailed" heading="مقدرناش نفتح التحويل" [error]="failure" [retryable]="failure.status !== 404" (retry)="reload()">
        <a srButton routerLink="/stores/transfers" i18n="@@transfers.back">كل التحويلات</a>
      </sr-state>
    } @else if (transfer(); as shown) {
      @if (shown.reason === 'WarehouseClosing') {
        <sr-note i18n="@@transfers.closingNote">التحويل ده اتعمل لما مخزن «{{ shown.fromName }}» اتوقف.</sr-note>
      }
      @if (shown.note) {
        <sr-note>{{ shown.note }}</sr-note>
      }
      <sr-table [caption]="heading()" [columns]="columns()" [rows]="shown.lines" [rowKey]="lineKey" minWidth="560px">
        <ng-template srCell="name" [srCellOf]="shown.lines" let-row>
          @if (canOpenProduct()) {
            <a [routerLink]="['/stores/products', row.productId]">{{ row.name }}</a>
          } @else {
            {{ row.name }}
          }
        </ng-template>
        <ng-template srCell="quantity" [srCellOf]="shown.lines" let-row>{{ row.quantity | srNumber: 3 }}</ng-template>
      </sr-table>
    } @else {
      <sr-skeleton height="260px" />
    }
  `,
  styleUrl: './transfers-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TransferDetailsPage {
  private readonly service = inject(TransfersService);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);

  /** The route's `:id`. */
  readonly id = input.required<string>();

  private readonly loaded = rxResource({
    params: () => Number(this.id()),
    stream: ({ params }) => this.service.get(params),
  });
  protected readonly transfer = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  protected readonly error = computed(() => resourceError(this.loaded.error()));
  protected readonly canOpenProduct = computed(() => this.auth.can(InventoryPermissions.productsView));

  protected readonly heading = computed(() => {
    const transfer = this.transfer();
    return transfer
      ? $localize`:@@transfers.heading:${transfer.number}:number: · من ${transfer.fromName}:from: لـ ${transfer.toName}:to:`
      : $localize`:@@route.transfer:تحويل`;
  });
  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.stores:المخازن` },
    { label: $localize`:@@nav.stores.transfers:التحويلات`, link: '/stores/transfers' },
    { label: this.transfer()?.number ?? $localize`:@@route.transfer:تحويل` },
  ]);
  protected readonly sub = computed(() => {
    const transfer = this.transfer();
    if (!transfer) {
      return '';
    }
    const locale = this.language.intlLocale();
    return [
      formatDate(locale, transfer.date, 'dateTime'),
      transfer.createdBy,
      countItems(locale, transfer.lines.length),
      countUnits(locale, transfer.totalQuantity),
    ]
      .filter(Boolean)
      .join(' · ');
  });

  protected readonly lineKey = (line: TransferLine) => line.productId;
  protected readonly columns = computed<readonly TableColumn<TransferLine>[]>(() => [
    { key: 'code', header: $localize`:@@product.code:الكود`, kind: 'code', width: '140px' },
    { key: 'name', header: $localize`:@@products.name:المنتج` },
    { key: 'quantity', header: $localize`:@@transfer.quantity:الكمية`, kind: 'number', width: '120px' },
    ...(this.auth.can(InventoryPermissions.stockViewCost)
      ? [{ key: 'unitCost', header: $localize`:@@stockCard.unitCost:تكلفة الوحدة`, kind: 'money', width: '130px' } as TableColumn<TransferLine>]
      : []),
  ]);

  protected readonly printing = signal(false);

  protected async print(): Promise<void> {
    if (this.printing()) {
      return;
    }
    this.printing.set(true);
    try {
      await openPdf(this.document, this.service.slip(Number(this.id())));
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
