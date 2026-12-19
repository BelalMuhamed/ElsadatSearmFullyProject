import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { createListQuery } from '../../shared/list/list-query';
import { SrDatePipe, SrNumberPipe } from '../../shared/pipes/format.pipes';
import { Button, CellDef, Chip, ModalService, Table, TableColumn } from '../../shared/ui';
import { RequestModal, RequestModalData } from './request-modal';
import { TransferRequestRow, requestStatus } from './transfers.models';

/** «طلباتي»: the goods I asked for out of other keepers' warehouses, and their answers (D146). */
@Component({
  selector: 'sr-my-requests',
  imports: [Button, CellDef, Chip, RouterLink, SrDatePipe, SrNumberPipe, Table],
  template: `
    <sr-table
      [caption]="title"
      [columns]="columns"
      [rows]="list.items()"
      [loading]="list.loading()"
      [error]="list.error()"
      (retry)="list.reload()"
      i18n-errorHeading="@@approvals.loadFailed"
      errorHeading="مقدرناش نجيب الطلبات"
      i18n-emptyHeading="@@transferRequest.none"
      emptyHeading="مبعتش طلبات لسه"
      i18n-emptyMessage="@@transferRequest.noneHint"
      emptyMessage="لما تحوّل من مخزن مش مخزنك، الطلب والرد عليه هيظهروا هنا."
      [page]="list.page()"
      [pageSize]="list.pageSize()"
      [total]="list.total()"
      (pageChange)="list.setPage($event)"
      (pageSizeChange)="list.setPageSize($event)"
      minWidth="980px"
    >
      <ng-template srCell="requestedAt" [srCellOf]="list.items()" let-row>{{ row.requestedAt | srDate: 'dateTime' }}</ng-template>
      <ng-template srCell="totalQuantity" [srCellOf]="list.items()" let-row>{{ row.totalQuantity | srNumber: 3 }}</ng-template>
      <ng-template srCell="approvedQuantity" [srCellOf]="list.items()" let-row>
        {{ row.approvedQuantity === null ? '—' : (row.approvedQuantity | srNumber: 3) }}
      </ng-template>
      <ng-template srCell="status" [srCellOf]="list.items()" let-row>
        <span class="answer">
          @switch (row.status) {
            @case (status.pending) {
              <sr-chip tone="warn" i18n="@@transferRequest.waiting">مستني الرد</sr-chip>
            }
            @case (status.approved) {
              <sr-chip tone="ok" i18n="@@approvals.statusApproved">اتوافق</sr-chip>
            }
            @case (status.rejected) {
              <sr-chip tone="bad" i18n="@@approvals.statusRejected">اترفض</sr-chip>
            }
            @default {
              <sr-chip i18n="@@transferRequest.withdrawn">سحبته</sr-chip>
            }
          }
          @if (row.decisionReason) {
            <span class="why">{{ row.decidedByName }}: «{{ row.decisionReason }}»</span>
          }
        </span>
      </ng-template>
      <ng-template srCell="transfer" [srCellOf]="list.items()" let-row>
        @if (row.transferId) {
          <a class="number" [routerLink]="['/stores/transfers', row.transferId]"><bdi>{{ row.transferNumber }}</bdi></a>
        } @else {
          —
        }
      </ng-template>
      <ng-template srCell="open" [srCellOf]="list.items()" let-row>
        <button srButton size="sm" type="button" (click)="open(row)" i18n="@@transferRequest.open">افتح</button>
      </ng-template>
    </sr-table>
  `,
  styleUrl: './transfers-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyRequests {
  private readonly modal = inject(ModalService);

  protected readonly title = $localize`:@@transferRequest.mine:طلباتي`;
  protected readonly status = requestStatus;
  protected readonly list = createListQuery<TransferRequestRow>({ path: 'stock-transfers/requests', filters: [] });

  protected readonly columns: readonly TableColumn<TransferRequestRow>[] = [
    { key: 'requestedAt', header: $localize`:@@statement.date:التاريخ`, width: '150px' },
    { key: 'from', header: $localize`:@@transfer.from:من`, value: (row) => row.fromName },
    { key: 'to', header: $localize`:@@transfer.to:إلى`, value: (row) => row.toName },
    { key: 'totalQuantity', header: $localize`:@@transferRequest.askedColumn:المطلوب`, kind: 'number', width: '90px' },
    { key: 'approvedQuantity', header: $localize`:@@transferRequest.approvedColumn:اللي اتوافق عليه`, kind: 'number', width: '130px' },
    { key: 'status', header: $localize`:@@approvals.answer:الرد`, width: '220px' },
    { key: 'transfer', header: $localize`:@@transfers.number:رقم التحويل`, width: '110px' },
    { key: 'open', header: $localize`:@@users.actions:إجراءات`, hideHeader: true, width: '90px' },
  ];

  protected async open(row: TransferRequestRow): Promise<void> {
    const ref = this.modal.open<boolean, RequestModalData>(RequestModal, { data: { id: row.id, isMine: true } });
    if (await firstValueFrom(ref.closed)) {
      this.list.reload();
    }
  }
}
