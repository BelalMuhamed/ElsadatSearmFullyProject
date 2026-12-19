import { DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { InventoryPermissions } from '../../core/permissions/permission-codes';
import { Button, DialogBody, DialogFooter, DialogHeader, Field, InputControl, Note, Skeleton } from '../../shared/ui';
import { WarehousesService } from '../warehouses/warehouses.service';
import { StartedCount } from './stock-counts.models';
import { StockCountsService } from './stock-counts.service';

/** «ابدأ جرد»: picks the warehouse, one I keep unless I approve counts (D151). Closes with the new count. */
@Component({
  selector: 'sr-start-count-modal',
  imports: [Button, DialogBody, DialogFooter, DialogHeader, Field, InputControl, Note, Skeleton],
  template: `
    <sr-dialog-header i18n-heading="@@stockCounts.startTitle" heading="ابدأ جرد" />
    <sr-dialog-body>
      @if (error(); as failure) {
        <sr-note tone="bad" role="alert">{{ failure.message }}</sr-note>
      }
      @if (warehouses(); as list) {
        @if (list.length) {
          <sr-field i18n-label="@@stock.warehouse" label="المخزن" required>
            <select srInput cdkFocusInitial (change)="pick($event)">
              <option value="" [selected]="picked() === null" i18n="@@stockCounts.pick">اختار المخزن</option>
              @for (item of list; track item.id) {
                <option [value]="item.id" [selected]="item.id === picked()" [disabled]="item.status === 'Counting'">
                  {{ item.status === 'Counting' ? counting(item.name) : item.name }}
                </option>
              }
            </select>
          </sr-field>
          <sr-note tone="warn" i18n="@@stockCounts.freeze">المخزن هيتقفل لأي حركة (بيع، شراء، تحويل، مرتجع) لحد ما الجرد يتعتمد أو يتلغي.</sr-note>
        } @else {
          <sr-note i18n="@@stockCounts.noneMine">مفيش مخزن شغال انت أمينه. الجرد بيعمله أمناء المخزن، أو اللي معاه صلاحية اعتماد الجرد.</sr-note>
        }
      } @else if (!error()) {
        <sr-skeleton [lines]="3" />
      }
    </sr-dialog-body>
    <sr-dialog-footer>
      <button srButton type="button" (click)="ref.close()" i18n="@@confirm.cancel">رجوع</button>
      @if (warehouses()?.length) {
        <button srButton variant="primary" type="button" [loading]="busy()" [disabledReason]="picked() === null ? needed : ''" (click)="start()" i18n="@@stockCounts.startTitle">ابدأ جرد</button>
      }
    </sr-dialog-footer>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StartCountModal {
  private readonly service = inject(StockCountsService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly approver = inject(AuthService).can(InventoryPermissions.stockCountsApprove);
  protected readonly ref = inject<DialogRef<StartedCount>>(DialogRef);

  private readonly loaded = rxResource({ stream: () => this.warehousesService.lookup() });
  /** One already being counted shows locked. */
  protected readonly warehouses = computed(() =>
    this.loaded.hasValue() ? this.loaded.value().filter(({ isMine, status }) => status !== 'Inactive' && (isMine || this.approver)) : null,
  );
  /** The only one that can be counted is picked already. */
  protected readonly picked = linkedSignal<number | null>(() => {
    const open = this.warehouses()?.filter(({ status }) => status === 'Active') ?? [];
    return open.length === 1 ? open[0].id : null;
  });

  protected readonly needed = $localize`:@@stockCounts.pickFirst:اختار المخزن الأول`;
  protected readonly busy = signal(false);
  private readonly failure = signal<ApiError | null>(null);
  protected readonly error = computed(() => this.failure() ?? resourceError(this.loaded.error()));

  protected counting(name: string): string {
    return $localize`:@@stockCounts.alreadyCounting:${name}:warehouse: — عليه جرد شغال`;
  }

  protected pick(event: Event): void {
    this.picked.set(Number((event.target as HTMLSelectElement).value) || null);
  }

  protected async start(): Promise<void> {
    const warehouseId = this.picked();
    if (this.busy() || warehouseId === null) {
      return;
    }
    this.busy.set(true);
    this.failure.set(null);
    try {
      this.ref.close(await firstValueFrom(this.service.start(warehouseId)));
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      this.failure.set(error);
    } finally {
      this.busy.set(false);
    }
  }
}
