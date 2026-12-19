import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { InventoryPermissions } from '../../core/permissions/permission-codes';
import { openPdf } from '../../shared/export/open-pdf';
import { formatMoney, formatNumber } from '../../shared/pipes/format.pipes';
import { joined } from '../../shared/text/counts';
import { Button, DialogBody, DialogFooter, DialogHeader, Field, InputControl, Note, Skeleton } from '../../shared/ui';
import { TransfersService } from '../transfers/transfers.service';
import { DeactivatedWarehouse } from './warehouses.models';
import { WarehousesService } from './warehouses.service';

export interface DeactivateModalData {
  readonly id: number;
  readonly name: string;
}

/**
 * «توقف مخزن …؟» (screen 35): what it holds, where it goes, and what happens to its keepers. After
 * the move it stays open with the transfer's number and its slip. The page reads the list again
 * however it closes.
 */
@Component({
  selector: 'sr-deactivate-modal',
  imports: [Button, DialogBody, DialogFooter, DialogHeader, Field, InputControl, Note, Skeleton],
  template: `
    <sr-dialog-header [heading]="heading()" />
    <sr-dialog-body>
      @if (error(); as failure) {
        <sr-note tone="bad" role="alert">{{ failure.message }}</sr-note>
      }
      @if (done(); as result) {
        <sr-note tone="ok" role="status">
          @if (result.transferNumber) {
            <ng-container i18n="@@deactivate.moved">الرصيد كله اتنقل لـ «{{ targetName() }}» في التحويل <bdi class="mono">{{ result.transferNumber }}</bdi>.</ng-container>
          } @else {
            <ng-container i18n="@@deactivate.doneEmpty">المخزن كان فاضي، فمفيش تحويل اتعمل.</ng-container>
          }
        </sr-note>
      } @else if (preview(); as held) {
        <p class="sub">{{ heldText() }}</p>
        @if (held.itemCount) {
          @if (held.targets.length) {
            <sr-field
              i18n-label="@@deactivate.target"
              label="انقل الرصيد لـ"
              required
              i18n-hint="@@deactivate.targetHint"
              hint="هيتعمل تحويل واحد بكل الأصناف بتكلفتها، وتقدر تطبع إذنه."
            >
              <select srInput cdkFocusInitial (change)="pick($event)">
                @for (item of held.targets; track item.id) {
                  <option [value]="item.id" [selected]="item.id === target()">{{ item.name }}</option>
                }
              </select>
            </sr-field>
          } @else {
            <sr-note tone="bad" i18n="@@deactivate.noTarget">مفيش مخزن تاني شغال ينفع يستقبل الرصيد. ضيف مخزن أو شغّل واحد موقوف الأول.</sr-note>
          }
        }
        @if (held.keeperNames.length) {
          <sr-note tone="warn" i18n="@@deactivate.keepers">المخزن هيبقى من غير أمناء: {{ names(held.keeperNames) }}. صلاحياتهم هتفضل زي ما هي، ولو محتاج تغيّرها غيّرها من صفحة المستخدمين.</sr-note>
        }
      } @else if (!error()) {
        <sr-skeleton [lines]="4" />
      }
    </sr-dialog-body>
    <sr-dialog-footer>
      @if (done(); as result) {
        @if (result.transferId !== null && canPrint) {
          <button srButton type="button" [loading]="printing()" (click)="print(result.transferId)" i18n="@@deactivate.print">اطبع الإذن</button>
        }
        <button srButton variant="primary" type="button" (click)="ref.close()" i18n="@@import.finish">خلصت</button>
      } @else {
        <button srButton type="button" (click)="ref.close()" i18n="@@confirm.cancel">رجوع</button>
        @if (preview(); as held) {
          @if (!held.itemCount) {
            <button srButton variant="danger" type="button" [loading]="busy()" (click)="deactivate()" i18n="@@warehouses.deactivate">أوقف المخزن</button>
          } @else if (held.targets.length) {
            <button srButton variant="danger" type="button" [loading]="busy()" (click)="deactivate()" i18n="@@deactivate.confirm">انقل الرصيد وأوقف المخزن</button>
          }
        }
      }
    </sr-dialog-footer>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DeactivateModal {
  private readonly service = inject(WarehousesService);
  private readonly transfers = inject(TransfersService);
  private readonly language = inject(LanguageService);
  private readonly document = inject(DOCUMENT);
  private readonly warehouse = inject<DeactivateModalData>(DIALOG_DATA);
  protected readonly ref = inject<DialogRef<void>>(DialogRef);
  protected readonly canPrint = inject(AuthService).can(InventoryPermissions.transfersView);

  private readonly loaded = rxResource({ stream: () => this.service.deactivatePreview(this.warehouse.id) });
  protected readonly preview = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  /** The default warehouse until another is picked. */
  protected readonly target = linkedSignal<number | null>(() => this.preview()?.targets[0]?.id ?? null);
  protected readonly targetName = computed(() => this.preview()?.targets.find((item) => item.id === this.target())?.name ?? '');

  protected names(names: readonly string[]): string {
    return joined(this.language.intlLocale(), names);
  }

  protected readonly busy = signal(false);
  protected readonly printing = signal(false);
  protected readonly done = signal<DeactivatedWarehouse | null>(null);
  private readonly failure = signal<ApiError | null>(null);
  protected readonly error = computed(() => this.failure() ?? resourceError(this.loaded.error()));

  protected readonly heading = computed(() =>
    this.done()
      ? $localize`:@@deactivate.doneTitle:«${this.warehouse.name}:name:» اتوقف`
      : $localize`:@@deactivate.title:توقف «${this.warehouse.name}:name:»؟`,
  );

  /** «فيه ٢٥٤ قطعة بقيمة ١٤٨٬٦٠٠ ج.م …»; without the value for whoever can't see costs. */
  protected readonly heldText = computed(() => {
    const held = this.preview();
    if (!held) {
      return '';
    }
    if (!held.itemCount) {
      return $localize`:@@deactivate.empty:المخزن فاضي، فمفيش رصيد يتنقل. مش هيظهر في أي حركة جديدة لحد ما تشغّله تاني.`;
    }
    const locale = this.language.intlLocale();
    const quantity = formatNumber(locale, held.totalQuantity, 3);
    return held.totalValue === null
      ? $localize`:@@deactivate.held:فيه ${quantity}:quantity: قطعة. مينفعش المخزن يتقفل وفيه بضاعة، فلازم تختار مخزن تتنقل له.`
      : $localize`:@@deactivate.heldValue:فيه ${quantity}:quantity: قطعة بقيمة ${formatMoney(locale, held.totalValue)}:value: ج.م. مينفعش المخزن يتقفل وفيه بضاعة، فلازم تختار مخزن تتنقل له.`;
  });

  protected pick(event: Event): void {
    this.target.set(Number((event.target as HTMLSelectElement).value));
  }

  protected async deactivate(): Promise<void> {
    if (this.busy()) {
      return;
    }
    this.busy.set(true);
    this.failure.set(null);
    try {
      this.done.set(await firstValueFrom(this.service.deactivate(this.warehouse.id, this.preview()?.itemCount ? this.target() : null)));
    } catch (error: unknown) {
      this.failed(error);
    } finally {
      this.busy.set(false);
    }
  }

  protected async print(transferId: number): Promise<void> {
    this.printing.set(true);
    this.failure.set(null);
    try {
      await openPdf(this.document, this.transfers.slip(transferId));
    } catch (error: unknown) {
      this.failed(error);
    } finally {
      this.printing.set(false);
    }
  }

  private failed(error: unknown): void {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    this.failure.set(error);
  }
}
