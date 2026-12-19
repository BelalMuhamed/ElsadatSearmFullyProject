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
import { SrNumberPipe, formatNumber } from '../../shared/pipes/format.pipes';
import { cleanNumber, quantityOf } from '../../shared/text/numbers';
import { Button, DialogBody, DialogFooter, DialogHeader, Note, Skeleton } from '../../shared/ui';
import { CreatedTransfer, TransferRequestLine, requestStatus } from './transfers.models';
import { TransfersService } from './transfers.service';

export interface RequestModalData {
  readonly id: number;
  /** Opened from «طلباتي»: its requester can take it back. */
  readonly isMine: boolean;
}

/**
 * A request for goods out of someone's warehouse (D146). Whoever decides it lowers the quantities
 * if need be and approves (D148); its requester reads it, and withdraws it while it waits. After
 * approving it stays open with the transfer's number and its slip. Closes with true when something
 * changed.
 */
@Component({
  selector: 'sr-request-modal',
  imports: [Button, DialogBody, DialogFooter, DialogHeader, Note, Skeleton, SrNumberPipe],
  template: `
    <sr-dialog-header [heading]="heading()" [leave]="close" />
    <sr-dialog-body>
      @if (error(); as failure) {
        <sr-note tone="bad" role="alert">{{ failure.message }}</sr-note>
      }
      @if (made(); as transfer) {
        <sr-note tone="ok" role="status" i18n="@@transferRequest.made">البضاعة اتنقلت في التحويل <bdi class="mono">{{ transfer.number }}</bdi>.</sr-note>
      } @else if (request(); as asked) {
        <p class="sub" i18n="@@transferRequest.route">من <b>{{ asked.fromName }}</b> لـ <b>{{ asked.toName }}</b> · طلبه {{ asked.requestedByName }}</p>
        <p class="sub" i18n="@@transferRequest.reason">السبب: «{{ asked.reason }}»</p>
        @if (asked.blockedReason) {
          <sr-note tone="warn">{{ asked.blockedReason }}</sr-note>
        }
        <ul>
          @for (line of asked.lines; track line.productId) {
            @let wrong = problem(line);
            <li>
              <span class="product">
                <b>{{ line.name }}</b>
                <span [class.bad]="wrong" [id]="'asked-' + line.productId">
                  @if (wrong) {
                    {{ wrong }}
                  } @else if (asked.status === pending) {
                    <ng-container i18n="@@transferRequest.askedAvailable">مطلوب {{ line.quantity | srNumber: 3 }} · متاح {{ line.available | srNumber: 3 }}</ng-container>
                  } @else {
                    <ng-container i18n="@@transferRequest.asked">مطلوب {{ line.quantity | srNumber: 3 }}</ng-container>
                  }
                </span>
              </span>
              @if (asked.canDecide) {
                <input
                  inputmode="decimal"
                  autocomplete="off"
                  i18n-aria-label="@@transferRequest.approvedOf"
                  aria-label="الكمية اللي هتتنقل من {{ line.name }}"
                  [attr.aria-invalid]="wrong ? true : null"
                  [attr.aria-describedby]="'asked-' + line.productId"
                  [value]="texts()[line.productId]"
                  (input)="type(line, $event)"
                />
              } @else if (line.approvedQuantity !== null) {
                <b class="approved" i18n="@@transferRequest.approvedQuantity">اتوافق على {{ line.approvedQuantity | srNumber: 3 }}</b>
              }
            </li>
          }
        </ul>
        @if (asked.canDecide) {
          <p class="hint" i18n="@@transferRequest.hint">تقدر تقلّل الكمية، أو تخليها صفر للصنف اللي مش هتبعته. الرصيد بيتنقل على طول بعد الموافقة.</p>
        }
        @if (asked.decisionReason) {
          <sr-note tone="bad" i18n="@@transferRequest.rejected">{{ asked.decidedByName }} رفض: «{{ asked.decisionReason }}»</sr-note>
        }
      } @else if (!error()) {
        <sr-skeleton [lines]="5" />
      }
    </sr-dialog-body>
    <sr-dialog-footer>
      @if (made(); as transfer) {
        @if (canPrint) {
          <button srButton type="button" [loading]="printing()" (click)="print(transfer.id)" i18n="@@deactivate.print">اطبع الإذن</button>
        }
        <button srButton variant="primary" type="button" (click)="close()" i18n="@@import.finish">خلصت</button>
      } @else {
        <button srButton type="button" (click)="close()" i18n="@@confirm.cancel">رجوع</button>
        @if (request(); as asked) {
          @if (asked.canDecide) {
            <button srButton variant="primary" type="button" [loading]="busy()" [disabledReason]="blocked()" (click)="approve()" i18n="@@transferRequest.approve">وافق وانقل البضاعة</button>
          } @else if (isMine && asked.status === pending) {
            <button srButton variant="danger" type="button" [loading]="busy()" (click)="withdraw()" i18n="@@transferRequest.withdraw">اسحب الطلب</button>
          }
        }
      }
    </sr-dialog-footer>
  `,
  styles: `
    ul {
      display: flex;
      flex-direction: column;
      margin: 8px 0;
      padding: 0;
      list-style: none;
    }
    li {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      padding-block: 10px;
      border-block-start: 1px solid var(--sr-line);
    }
    .product {
      display: flex;
      flex-direction: column;
      min-inline-size: 0;
      overflow-wrap: anywhere;
    }
    .product span,
    .hint {
      color: var(--sr-text-muted);
      font-size: 12.5px;
    }
    .product .bad {
      color: var(--sr-bad);
    }
    .sub,
    .hint {
      margin: 0 0 6px;
    }
    .approved {
      flex: none;
      font-size: 13px;
    }
    input {
      flex: none;
      inline-size: 92px;
      block-size: 44px;
      border: 1px solid var(--sr-control-border);
      border-radius: var(--sr-radius-control);
      background: var(--sr-control-bg);
      color: var(--sr-text);
      font: 700 16px var(--sr-font);
      text-align: center;
    }
    input[aria-invalid] {
      border-color: var(--sr-input-err-border);
      background: var(--sr-input-err-bg);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RequestModal {
  private readonly service = inject(TransfersService);
  private readonly language = inject(LanguageService);
  private readonly document = inject(DOCUMENT);
  private readonly data = inject<RequestModalData>(DIALOG_DATA);
  private readonly ref = inject<DialogRef<boolean>>(DialogRef);
  protected readonly canPrint = inject(AuthService).can(InventoryPermissions.transfersView);
  protected readonly isMine = this.data.isMine;
  protected readonly pending = requestStatus.pending;

  private readonly loaded = rxResource({ stream: () => this.service.request(this.data.id) });
  protected readonly request = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  private readonly failure = signal<ApiError | null>(null);
  protected readonly error = computed(() => this.failure() ?? resourceError(this.loaded.error()));

  protected readonly heading = computed(() =>
    this.made() ? $localize`:@@transferRequest.doneTitle:اتوافق على الطلب` : $localize`:@@transferRequest.title:طلب تحويل بضاعة`,
  );

  /** The quantities as typed, by product: what was asked, or what is left of it. */
  protected readonly texts = linkedSignal<Readonly<Record<number, string>>>(() =>
    Object.fromEntries(
      (this.request()?.lines ?? []).map(({ productId, quantity, available }) => [productId, this.number(Math.max(Math.min(quantity, available), 0))]),
    ),
  );
  protected readonly busy = signal(false);
  protected readonly printing = signal(false);
  protected readonly made = signal<CreatedTransfer | null>(null);

  protected type({ productId }: TransferRequestLine, event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.texts.update((texts) => ({ ...texts, [productId]: text }));
  }

  protected problem(line: TransferRequestLine): string {
    if (!this.request()?.canDecide) {
      return '';
    }
    const approved = this.approvedOf(line);
    if (approved === null) {
      return $localize`:@@transferRequest.invalid:اكتب كمية من صفر لحد المطلوب (${this.number(line.quantity)}:quantity:)`;
    }
    return approved > line.available ? $localize`:@@transfer.tooMuch:متاح ${this.number(line.available)}:quantity: بس — قلّل الكمية` : '';
  }

  protected readonly blocked = computed(() => {
    const request = this.request();
    if (!request) {
      return '';
    }
    if (request.blockedReason) {
      return request.blockedReason;
    }
    if (request.lines.some((line) => this.problem(line))) {
      return $localize`:@@transferRequest.fix:صلّح الكميات الأول`;
    }
    return request.lines.every((line) => this.approvedOf(line) === 0)
      ? $localize`:@@transferRequest.allZero:كل الكميات صفر. لو مش موافق، ارفض الطلب بسبب`
      : '';
  });

  protected async approve(): Promise<void> {
    const request = this.request();
    if (!request || this.busy() || this.blocked()) {
      return;
    }
    const lines = request.lines.map((line) => ({ productId: line.productId, quantity: this.approvedOf(line) ?? 0 }));
    await this.run(async () => this.made.set(await firstValueFrom(this.service.approve(request.id, lines))));
  }

  protected async withdraw(): Promise<void> {
    const request = this.request();
    if (request && !this.busy()) {
      await this.run(async () => {
        await firstValueFrom(this.service.withdraw(request.approvalId));
        this.ref.close(true);
      });
    }
  }

  protected async print(transferId: number): Promise<void> {
    this.printing.set(true);
    this.failure.set(null);
    try {
      await openPdf(this.document, this.service.slip(transferId));
    } catch (error: unknown) {
      this.failed(error);
    } finally {
      this.printing.set(false);
    }
  }

  protected readonly close = (): void => this.ref.close(this.made() !== null);

  private async run(work: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.failure.set(null);
    try {
      await work();
    } catch (error: unknown) {
      this.failed(error);
      this.loaded.reload(); // answered by someone else, or the stock has moved
    } finally {
      this.busy.set(false);
    }
  }

  /** What is typed for a line when it is from zero to what was asked, else null. */
  private approvedOf(line: TransferRequestLine): number | null {
    const text = this.texts()[line.productId] ?? '';
    const approved = cleanNumber(text) !== '' && Number(cleanNumber(text)) === 0 ? 0 : quantityOf(text);
    return approved !== null && approved <= line.quantity ? approved : null;
  }

  private failed(error: unknown): void {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    this.failure.set(error);
  }

  private number(value: number): string {
    return formatNumber(this.language.intlLocale(), value, 3);
  }
}
